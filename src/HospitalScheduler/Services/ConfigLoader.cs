// Autor: David Vepřek

using HospitalScheduler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace HospitalScheduler.Services
{
    public class ConfigLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public HospitalConfig Load(string fileName)
        {
            string fullPath = FindConfigPath(fileName);
            string jsonText = File.ReadAllText(fullPath);

            HospitalConfig? config = JsonSerializer.Deserialize<HospitalConfig>(jsonText, JsonOptions);

            if (config == null)
                throw new InvalidDataException($"Soubor '{fullPath}' je prázdný nebo neplatný JSON.");

            return config;
        }

        private static string FindConfigPath(string fileName)
        {
            if (File.Exists(fileName))
                return Path.GetFullPath(fileName);

            string? found = SearchUpForConfig(Directory.GetCurrentDirectory(), fileName)
                         ?? SearchUpForConfig(AppContext.BaseDirectory, fileName);

            if (found != null)
                return found;

            throw new FileNotFoundException($"Konfigurační soubor '{fileName}' nebyl nalezen.");
        }

        private static string? SearchUpForConfig(string startDir, string fileName)
        {
            string? dir = startDir;
            while (dir != null)
            {
                string candidate = Path.Combine(dir, "configs", fileName);
                if (File.Exists(candidate))
                    return candidate;

                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }
    }
}
