using Microsoft.AspNetCore.Mvc;
using Microsoft.ML.OnnxRuntime;
using BAML.Runtime;

namespace BAML.Api.Controllers
{

    /// <summary>
    /// Controller for managing ONNX model repositories and inference sessions.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class OnnxModelController : ControllerBase
    {
        private readonly DirectMlService _directMlService;
        private readonly TokenizerService _tokenizerService;
        private readonly OnnxModelStore _modelStore;
        private readonly ILogger<OnnxModelController> _logger;

        // Track which model repos are loaded (repo ID -> list of session IDs).
        private readonly Dictionary<string, List<Guid>> _loadedRepos = new();

        public OnnxModelController(
            DirectMlService directMlService,
            TokenizerService tokenizerService,
            OnnxModelStore modelStore,
            ILogger<OnnxModelController> logger)
        {
            _directMlService = directMlService ?? throw new ArgumentNullException(nameof(directMlService));
            _tokenizerService = tokenizerService ?? throw new ArgumentNullException(nameof(tokenizerService));
            _modelStore = modelStore ?? throw new ArgumentNullException(nameof(modelStore));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Lists all available model repositories in the ONNX models directory.
        /// </summary>
        [HttpGet("repositories")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [Tags("ONNX Models")]
        public async Task<ActionResult<List<OnnxModelRepo>>> ListRepositoriesAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Listing ONNX model repositories");

                // Update loaded state on the repo objects directly
                foreach (var repo in _modelStore.ModelRepositories)
                {
                    repo.IsLoaded = _loadedRepos.ContainsKey(repo.ModelId);
                    repo.LoadedSessionCount = _loadedRepos.TryGetValue(repo.ModelId, out var sessions) ? sessions.Count : 0;
                }

                return Ok(_modelStore.ModelRepositories.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing ONNX model repositories");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error listing repositories: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets detailed information about a specific model repository.
        /// </summary>
        [HttpGet("repositories/{repoId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("ONNX Models")]
        public async Task<ActionResult<RepoDetails>> GetRepositoryDetailsAsync(
            string repoId,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Getting details for repository {RepoId}", repoId);

                var repo = _modelStore.ModelRepositories.FirstOrDefault(r => 
                    r.ModelId.Equals(repoId, StringComparison.OrdinalIgnoreCase));

                if (repo == null)
                {
                    return NotFound($"Repository '{repoId}' not found");
                }

                var isLoaded = _loadedRepos.TryGetValue(repoId, out var sessions);
                var tokenizerPath = FindTokenizerPath(repo);

                // Update repo state
                repo.IsLoaded = isLoaded;
                repo.LoadedSessionCount = sessions?.Count ?? 0;

                var details = new RepoDetails
                {
                    Repo = repo,
                    LoadedSessions = sessions?.Select(sid => _directMlService.GetSession(sid))
                        .Where(s => s != null)
                        .Select(s => ToSessionInfo(s!))
                        .ToList() ?? [],
                    TokenizerPath = tokenizerPath,
                    HasTokenizer = tokenizerPath != null
                };

                return Ok(details);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting repository details for {RepoId}", repoId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error getting details: {ex.Message}");
            }
        }

        /// <summary>
        /// Loads all ONNX weight files from a model repository and optionally the tokenizer.
        /// Each .onnx file gets its own inference session.
        /// </summary>
        [HttpPost("repositories/{repoId}/load")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("ONNX Models")]
        public async Task<ActionResult<RepoLoadResult>> LoadRepositoryAsync(
            string repoId,
            [FromBody] LoadModelRepoRequest? request = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                request ??= new LoadModelRepoRequest { ModelRepoId = repoId };

                _logger.LogInformation("Loading model repository {RepoId} on {Provider}", 
                    repoId, request.PreferredProvider);

                // 1. Find the repository.
                var repo = _modelStore.ModelRepositories.FirstOrDefault(r => 
                    r.ModelId.Equals(repoId, StringComparison.OrdinalIgnoreCase));

                if (repo == null)
                {
                    return NotFound($"Repository '{repoId}' not found");
                }

                // 2. Check if already loaded.
                if (_loadedRepos.ContainsKey(repoId))
                {
                    _logger.LogWarning("Repository {RepoId} is already loaded", repoId);
                    return BadRequest($"Repository '{repoId}' is already loaded. Unload it first.");
                }

                var loadedSessions = new List<SessionInfo>();

                // 3. Load each .onnx file as a separate session.
                foreach (var weightsFile in repo.ModelWeightsFiles)
                {
                    var options = new OnnxModelOptions
                    {
                        ModelPath = weightsFile,
                        PreferredProvider = request.PreferredProvider,
                        DeviceId = request.DeviceId
                    };

                    var session = await _directMlService.CreateSessionAsync(options, cancellationToken);
                    if (session == null)
                    {
                        _logger.LogError("Failed to load session for {WeightsFile}", weightsFile);
                        continue; // Skip this file, continue with others.
                    }

                    loadedSessions.Add(ToSessionInfo(session));
                    _logger.LogInformation("Loaded session {SessionId} for {FileName}", 
                        session.Id, Path.GetFileName(weightsFile));
                }

                if (loadedSessions.Count == 0)
                {
                    return BadRequest("No ONNX weight files could be loaded from this repository");
                }

                // 4. Track loaded sessions for this repo.
                _loadedRepos[repoId] = loadedSessions.Select(s => s.SessionId).ToList();

                // 5. Optionally load tokenizer.
                bool tokenizerLoaded = false;
                string? tokenizerPath = null;
                int vocabSize = 0;

                if (request.LoadTokenizer)
                {
                    tokenizerPath = FindTokenizerPath(repo);
                    if (tokenizerPath != null)
                    {
                        var tokenizer = await _tokenizerService.LoadTokenizerForModelAsync(repo, 
                            addBeginningOfSentence: false,  // T5 has no BOS
                            addEndOfSentence: true,          // T5 needs EOS
                            cancellationToken);

                        if (tokenizer != null)
                        {
                            tokenizerLoaded = true;
                            vocabSize = tokenizer.Vocabulary.Count;
                            _logger.LogInformation("Loaded tokenizer for {RepoId}: {VocabSize} vocabulary entries", 
                                repoId, vocabSize);
                        }
                    }
                }

                // 6. Build response.
                var result = new RepoLoadResult
                {
                    RepoId = repo.ModelId,
                    RepoPath = repo.ModelRepoPath,
                    Sessions = loadedSessions,
                    TokenizerLoaded = tokenizerLoaded,
                    TokenizerPath = tokenizerPath,
                    TokenizerVocabSize = vocabSize
                };

                _logger.LogInformation("Successfully loaded {RepoId} with {SessionCount} session(s), tokenizer={TokenizerLoaded}", 
                    repoId, loadedSessions.Count, tokenizerLoaded);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading repository {RepoId}", repoId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error loading repository: {ex.Message}");
            }
        }

        /// <summary>
        /// Unloads all sessions for a specific model repository.
        /// </summary>
        [HttpPost("repositories/{repoId}/unload")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("ONNX Models")]
        public async Task<IActionResult> UnloadRepositoryAsync(
            string repoId,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Unloading model repository {RepoId}", repoId);

                if (!_loadedRepos.TryGetValue(repoId, out var sessionIds))
                {
                    return NotFound($"Repository '{repoId}' is not loaded");
                }

                // Dispose all sessions for this repo.
                foreach (var sessionId in sessionIds)
                {
                    _directMlService.DisposeSession(sessionId);
                }

                // Remove from tracking.
                _loadedRepos.Remove(repoId);

                // Clear tokenizer cache for this repo.
                var repo = _modelStore.ModelRepositories.FirstOrDefault(r => 
                    r.ModelId.Equals(repoId, StringComparison.OrdinalIgnoreCase));
                if (repo != null)
                {
                    var tokenizerPath = FindTokenizerPath(repo);
                    if (tokenizerPath != null)
                    {
                        var tokenizer = _tokenizerService.GetLoadedTokenizer(tokenizerPath);
                        if (tokenizer != null)
                        {
                            _tokenizerService.ClearCache(); // Simple approach: clear all.
                        }
                    }
                }

                _logger.LogInformation("Successfully unloaded {RepoId} ({SessionCount} sessions)", 
                    repoId, sessionIds.Count);

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error unloading repository {RepoId}", repoId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error unloading repository: {ex.Message}");
            }
        }

        /// <summary>
        /// Runs inference on a specific session from a loaded repository.
        /// </summary>
        [HttpPost("repositories/{repoId}/sessions/{sessionId}/run")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [Tags("ONNX Models")]
        public async Task<ActionResult<Dictionary<string, object>>> RunInferenceAsync(
            string repoId,
            Guid sessionId,
            [FromBody] RunInferenceRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Running inference on session {SessionId} for repo {RepoId}", 
                    sessionId, repoId);

                // Check if repo is loaded.
                if (!_loadedRepos.TryGetValue(repoId, out var sessionIds) || !sessionIds.Contains(sessionId))
                {
                    return NotFound($"Session {sessionId} not found in repository '{repoId}'");
                }

                var session = _directMlService.GetSession(sessionId);
                if (session == null || !session.IsActive)
                {
                    return NotFound($"Session {sessionId} is not active");
                }

                // TODO: Parse input tensors from request.Inputs (currently just float arrays).
                // For now, this is a placeholder.

                return StatusCode(StatusCodes.Status501NotImplemented, 
                    "Inference endpoint is under construction. Use DirectMlController for now.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running inference on session {SessionId}", sessionId);
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error running inference: {ex.Message}");
            }
        }

        /// <summary>
        /// Lists all currently loaded sessions.
        /// </summary>
        [HttpGet("sessions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [Tags("ONNX Models")]
        public async Task<ActionResult<List<SessionInfo>>> ListSessionsAsync(CancellationToken cancellationToken)
        {
            try
            {
                var sessions = _directMlService.Sessions.Values
                    .Where(s => s.IsActive)
                    .Select(ToSessionInfo)
                    .ToList();

                return Ok(sessions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listing sessions");
                return StatusCode(StatusCodes.Status500InternalServerError, $"Error listing sessions: {ex.Message}");
            }
        }

        #region Helper Methods

        private string? FindTokenizerPath(OnnxModelRepo repo)
        {
            var tokenizerFiles = Directory.GetFiles(
                repo.ModelRepoPath,
                "tokenizer.json",
                SearchOption.AllDirectories);

            return tokenizerFiles.FirstOrDefault();
        }

        private static SessionInfo ToSessionInfo(OnnxInferenceSession session)
        {
            return new SessionInfo
            {
                SessionId = session.Id,
                ModelFile = Path.GetFileName(session.ModelPath ?? "unknown"),
                DeviceName = session.Device.Name,
                Provider = session.Options.PreferredProvider,
                Inputs = session.InputNames,
                Outputs = session.OutputNames,
                IsActive = session.IsActive,
                LoadedAt = session.CreatedAt
            };
        }

        #endregion
    }
}