// Autor: David Vepřek
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HospitalScheduler.Services
{
    public class RunLogger
    {
        private readonly string _filePath;
        private readonly object _fileLock = new();

        public string FilePath => _filePath;

        public RunLogger(string logFolder = "logs")
        {
            Directory.CreateDirectory(logFolder);
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            _filePath = Path.Combine(logFolder, $"run_{timestamp}.log");
        }

        public void Log(string message)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";

            lock (_fileLock)
            {
                File.AppendAllText(_filePath, line);
            }
        }
    }
}
