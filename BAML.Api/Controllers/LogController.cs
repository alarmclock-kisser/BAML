using Microsoft.AspNetCore.Mvc;
using RoFMLogger;

namespace BAML.Api.Controllers
{
    /// <summary>
    /// Controller for retrieving and managing server log lines (used by the WebApp sidebar).
    /// </summary>
    [ApiController]
    public class LogController : ControllerBase
    {
        private readonly IRollingFileMemoryLogger _logger;

        public LogController(IRollingFileMemoryLogger logger)
        {
            this._logger = logger;
        }

        /// <summary>Returns the last <paramref name="nLastMax"/> server log lines (all lines when null/0).</summary>
        [HttpGet("log-lines")]
        [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
        public ActionResult<IEnumerable<string>> GetLogLines(int? nLastMax = null)
        {
            try
            {
                var lines = this._logger.GetLogLines();
                return this.Ok(lines.TakeLast(nLastMax is > 0 ? nLastMax.Value : lines.Count));
            }
            catch
            {
                return this.Ok(Array.Empty<string>());
            }
        }

        /// <summary>Returns the full server log as a downloadable text file.</summary>
        [HttpGet("log-file")]
        public ActionResult GetLogFile()
        {
            try
            {
                var logLines = this._logger.GetLogLines();
                return this.File(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, logLines)), "text/plain", "baml-server.log");
            }
            catch (Exception ex)
            {
                var pd = new ProblemDetails
                {
                    Title = "Error retrieving log file",
                    Detail = ex.Message,
                    Status = 500
                };
                return this.StatusCode(500, pd);
            }
        }

        /// <summary>Writes a comment line into the server log.</summary>
        [HttpPost("log-comment")]
        public ActionResult LogComment([FromBody] string comment)
        {
            try
            {
                this._logger.Log(comment);
                return this.Ok();
            }
            catch (Exception ex)
            {
                var pd = new ProblemDetails
                {
                    Title = "Error logging comment",
                    Detail = ex.Message,
                    Status = 500
                };
                return this.StatusCode(500, pd);
            }
        }

        /// <summary>Clears the in-memory server log.</summary>
        [HttpDelete("log-clear")]
        public ActionResult ClearLog()
        {
            try
            {
                this._logger.ClearLogs();
                return this.Ok();
            }
            catch (Exception ex)
            {
                var pd = new ProblemDetails
                {
                    Title = "Error clearing log",
                    Detail = ex.Message,
                    Status = 500
                };
                return this.StatusCode(500, pd);
            }
        }
    }
}