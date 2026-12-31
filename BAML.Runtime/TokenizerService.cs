using Microsoft.ML.Tokenizers;
using RoFMLogger;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BAML.Runtime
{
    /// <summary>
    /// Service for loading and managing HuggingFace tokenizer.json files
    /// using Microsoft.ML.Tokenizers. Integrates with OnnxModelStore to
    /// discover tokenizer configs alongside ONNX models.
    /// </summary>
    public sealed class TokenizerService : IDisposable
    {
        private readonly RollingFileMemoryLogger _logger;
        private readonly OnnxModelStore _modelStore;
        private readonly ConcurrentDictionary<string, SentencePieceTokenizer> _tokenizers;
        private readonly SemaphoreSlim _loadLock = new(1, 1);
        private bool _disposed;

        /// <summary>
        /// Creates a new tokenizer service.
        /// </summary>
        /// <param name="modelStore">The ONNX model store containing repositories with tokenizer configs.</param>
        /// <param name="logger">Optional logger; defaults to RollingFileMemoryLogger.</param>
        public TokenizerService(OnnxModelStore modelStore, RollingFileMemoryLogger? logger = null)
        {
            _modelStore = modelStore ?? throw new ArgumentNullException(nameof(modelStore));
            _logger = logger ?? new RollingFileMemoryLogger();
            _tokenizers = new ConcurrentDictionary<string, SentencePieceTokenizer>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Loads a tokenizer from a specific file path.
        /// </summary>
        /// <param name="tokenizerPath">Path to the tokenizer.json file.</param>
        /// <param name="addBeginningOfSentence">Whether to add BOS token (T5: false).</param>
        /// <param name="addEndOfSentence">Whether to add EOS token (T5: true).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The loaded tokenizer, or null if loading failed.</returns>
        public async Task<SentencePieceTokenizer?> LoadTokenizerAsync(
            string tokenizerPath,
            bool addBeginningOfSentence = false,
            bool addEndOfSentence = true,
            CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TokenizerService));
            }

            if (string.IsNullOrEmpty(tokenizerPath) || !File.Exists(tokenizerPath))
            {
                _logger.LogError($"Tokenizer file not found: {tokenizerPath}");
                return null;
            }

            // Check cache first.
            if (_tokenizers.TryGetValue(tokenizerPath, out var cached))
            {
                _logger.LogInfo($"Tokenizer already loaded: {tokenizerPath}");
                return cached;
            }

            await _loadLock.WaitAsync(cancellationToken);
            try
            {
                // Double-check after acquiring lock.
                if (_tokenizers.TryGetValue(tokenizerPath, out cached))
                {
                    return cached;
                }

                return await Task.Run<SentencePieceTokenizer?>(() =>
                {
                    try
                    {
                        _logger.LogInfo($"Loading tokenizer from {tokenizerPath} (BOS={addBeginningOfSentence}, EOS={addEndOfSentence})");

                        using var stream = File.OpenRead(tokenizerPath);
                        var tokenizer = SentencePieceTokenizer.CreateFromTokenizerJson(
                            stream,
                            addBeginningOfSentence: addBeginningOfSentence,
                            addEndOfSentence: addEndOfSentence);

                        _tokenizers[tokenizerPath] = tokenizer;
                        _logger.LogInfo($"Successfully loaded tokenizer with {tokenizer.Vocabulary.Count} vocabulary entries");

                        return tokenizer;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Failed to load tokenizer from {tokenizerPath}: {ex.Message}");
                        return null;
                    }
                }, cancellationToken);
            }
            finally
            {
                _loadLock.Release();
            }
        }

        /// <summary>
        /// Finds and loads a tokenizer.json for a specific ONNX model repository.
        /// Searches recursively in the model directory for tokenizer.json files.
        /// </summary>
        /// <param name="modelRepo">The model repository to search for tokenizers.</param>
        /// <param name="addBeginningOfSentence">Whether to add BOS token.</param>
        /// <param name="addEndOfSentence">Whether to add EOS token.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The loaded tokenizer, or null if no tokenizer found or loading failed.</returns>
        public async Task<SentencePieceTokenizer?> LoadTokenizerForModelAsync(
            OnnxModelRepo modelRepo,
            bool addBeginningOfSentence = false,
            bool addEndOfSentence = true,
            CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TokenizerService));
            }

            ArgumentNullException.ThrowIfNull(modelRepo);

            // Search for tokenizer.json in the model directory (recursive).
            var tokenizerFiles = Directory.GetFiles(
                modelRepo.ModelRepoPath,
                "tokenizer.json",
                SearchOption.AllDirectories);

            if (tokenizerFiles.Length == 0)
            {
                _logger.LogWarning($"No tokenizer.json found in model repository: {modelRepo.ModelId}");
                return null;
            }

            // Use the first one found.
            var tokenizerPath = tokenizerFiles[0];
            _logger.LogInfo($"Found tokenizer.json for model '{modelRepo.ModelId}': {tokenizerPath}");

            return await LoadTokenizerAsync(tokenizerPath, addBeginningOfSentence, addEndOfSentence, cancellationToken);
        }

        /// <summary>
        /// Encodes text to token IDs using the specified tokenizer.
        /// </summary>
        /// <param name="tokenizer">The tokenizer to use.</param>
        /// <param name="text">The text to encode.</param>
        /// <returns>Array of token IDs.</returns>
        public int[] EncodeToIds(SentencePieceTokenizer tokenizer, string text)
        {
            ArgumentNullException.ThrowIfNull(tokenizer);
            ArgumentNullException.ThrowIfNull(text);

            var ids = tokenizer.EncodeToIds(text);
            _logger.LogInfo($"Encoded '{text}' ({text.Length} chars) to {ids.Count} tokens");

            return ids.ToArray();
        }

        /// <summary>
        /// Encodes text to token IDs with attention mask.
        /// </summary>
        /// <param name="tokenizer">The tokenizer to use.</param>
        /// <param name="text">The text to encode.</param>
        /// <returns>Tuple of (tokenIds, attentionMask).</returns>
        public (int[] TokenIds, int[] AttentionMask) EncodeWithAttentionMask(SentencePieceTokenizer tokenizer, string text)
        {
            var ids = EncodeToIds(tokenizer, text);
            var mask = new int[ids.Length];
            Array.Fill(mask, 1);

            return (ids, mask);
        }

        /// <summary>
        /// Decodes token IDs back to text.
        /// </summary>
        /// <param name="tokenizer">The tokenizer to use.</param>
        /// <param name="tokenIds">The token IDs to decode.</param>
        /// <param name="skipSpecialTokens">Whether to skip special tokens.</param>
        /// <returns>The decoded text.</returns>
        public string DecodeIds(SentencePieceTokenizer tokenizer, IReadOnlyList<int> tokenIds, bool skipSpecialTokens = true)
        {
            ArgumentNullException.ThrowIfNull(tokenizer);
            ArgumentNullException.ThrowIfNull(tokenIds);

            var text = tokenizer.Decode(tokenIds.ToArray(), skipSpecialTokens);
            _logger.LogInfo($"Decoded {tokenIds.Count} tokens to '{text}'");

            return text;
        }

        /// <summary>
        /// Gets a loaded tokenizer by path (from cache).
        /// </summary>
        /// <param name="tokenizerPath">Path to the tokenizer.json file.</param>
        /// <returns>The cached tokenizer, or null if not loaded.</returns>
        public SentencePieceTokenizer? GetLoadedTokenizer(string tokenizerPath)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TokenizerService));
            }

            return _tokenizers.TryGetValue(tokenizerPath, out var tokenizer) ? tokenizer : null;
        }

        /// <summary>
        /// Lists all currently loaded tokenizers.
        /// </summary>
        /// <returns>Dictionary of path to tokenizer.</returns>
        public IReadOnlyDictionary<string, SentencePieceTokenizer> GetLoadedTokenizers()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TokenizerService));
            }

            return _tokenizers.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        /// <summary>
        /// Clears the tokenizer cache and disposes all loaded tokenizers.
        /// </summary>
        public void ClearCache()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TokenizerService));
            }

            foreach (var tokenizer in _tokenizers.Values)
            {
                // SentencePieceTokenizer doesn't implement IDisposable, but we clear the cache anyway.
                // The tokenizer will be garbage collected.
            }

            _tokenizers.Clear();
            _logger.LogInfo("Cleared tokenizer cache");
        }

        /// <summary>
        /// Discovers all ONNX model repositories that have accompanying tokenizer.json files.
        /// </summary>
        /// <returns>List of model repositories with tokenizer configs.</returns>
        public List<OnnxModelRepo> DiscoverModelsWithTokenizers()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(TokenizerService));
            }

            var reposWithTokenizers = new List<OnnxModelRepo>();

            foreach (var repo in _modelStore.ModelRepositories)
            {
                var tokenizerFiles = Directory.GetFiles(
                    repo.ModelRepoPath,
                    "tokenizer.json",
                    SearchOption.AllDirectories);

                if (tokenizerFiles.Length > 0)
                {
                    reposWithTokenizers.Add(repo);
                    _logger.LogInfo($"Model '{repo.ModelId}' has {tokenizerFiles.Length} tokenizer config(s)");
                }
            }

            _logger.LogInfo($"Discovered {reposWithTokenizers.Count} model(s) with tokenizer configs");
            return reposWithTokenizers;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            ClearCache();
            _loadLock.Dispose();
            _disposed = true;

            _logger.LogInfo("Disposed TokenizerService");
        }
    }
}