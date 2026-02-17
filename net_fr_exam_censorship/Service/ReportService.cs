using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;



namespace net_fr_exam_censorship.Service
{
    public static class ReportService
    {
        private static readonly object _lock = new();
        private static readonly List<ReportEntry> _entries = new();
        private static readonly Dictionary<string, int> _wordStats = new();

        public static void AddEntry(string path, int replacements,
                            List<string> words, string text)
        {
            lock (_lock)
            {
                _entries.Add(new ReportEntry
                {
                    FilePath = path,
                    FileSize = new FileInfo(path).Length,
                    Replacements = replacements
                });

                foreach (var word in words)
                {
                    int count = Regex.Matches(text, word, RegexOptions.IgnoreCase).Count;

                    if (count > 0)
                    {
                        if (_wordStats.ContainsKey(word))
                            _wordStats[word] += count;
                        else
                            _wordStats[word] = count;
                    }
                }
            }
        }


        public static void Generate(string reportPath)
        {
            using var writer = new StreamWriter(reportPath);

            writer.WriteLine("=== REPORT ===");

            foreach (var e in _entries)
            {
                writer.WriteLine($"File: {e.FilePath}");
                writer.WriteLine($"Size: {e.FileSize}");
                writer.WriteLine($"Replacements: {e.Replacements}");
                writer.WriteLine("--------------------");
            }

            writer.WriteLine("=== TOP 10 WORDS ===");
            foreach (var w in _wordStats
                .OrderByDescending(x => x.Value)
                .Take(10))
            {
                writer.WriteLine($"{w.Key} - {w.Value}");
            }
        }
    }

    internal class ReportEntry
    {
        public string FilePath { get; set; }
        public long FileSize { get; set; }
        public int Replacements { get; set; }
    }
}
