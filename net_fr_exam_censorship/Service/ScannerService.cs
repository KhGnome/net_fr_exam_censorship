using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;



namespace net_fr_exam_censorship.Service
{
    public class ScannerService
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly ManualResetEventSlim _pauseEvent = new(true);

        public event Action<int> ProgressChanged;
        public event Action<string> FileFound;

        public async Task StartAsync(
            List<string> forbiddenWords,
            string outputFolder)
        {
            var drives = DriveInfo.GetDrives()
                .Where(d => d.IsReady)
                .Select(d => d.RootDirectory.FullName);

            //var allFiles = drives.SelectMany(d =>
            //{
            //    try { return Directory.EnumerateFiles(d, "*.*", SearchOption.AllDirectories); }
            //    catch { return Enumerable.Empty<string>(); }
            //}).ToList();//old ninworking code

            //new one
            int processed = 0;
            await Task.Run(() =>
            {
                Parallel.ForEach(drives, new ParallelOptions
                {
                    CancellationToken = _cts.Token,
                    MaxDegreeOfParallelism = Environment.ProcessorCount
                },
                drive =>
                {
                    try
                    {
                        foreach (var file in Directory.EnumerateFiles(
                                     drive, "*.*", SearchOption.AllDirectories))
                        {
                            _pauseEvent.Wait();

                            try
                            {
                                FileProcessor(file, forbiddenWords, outputFolder);
                            }
                            catch { }

                            Interlocked.Increment(ref processed);
                        }
                    }
                    catch (UnauthorizedAccessException) { }
                    catch (IOException) { }
                });
            });

            //

        //    int total = allFiles.Count;
       

        //    await Task.Run(() =>
        //    {
        //        Parallel.ForEach(allFiles, new ParallelOptions
        //        {
        //            CancellationToken = _cts.Token,
        //            MaxDegreeOfParallelism = Environment.ProcessorCount
        //        },
        //        file =>
        //        {
        //            _pauseEvent.Wait();
        //            FileProcessor(file, forbiddenWords, outputFolder);

        //            Interlocked.Increment(ref processed);
        //            ProgressChanged?.Invoke((processed * 100) / total);
        //        });
        //    });
        }

        private void FileProcessor(string filePath, List<string> forbiddenWords, string outputFolder)
        {
            try
            {
                var text = File.ReadAllText(filePath);
                bool contains = false;
                int replacements = 0;

                foreach (var word in forbiddenWords)
                {
                    int count = Regex.Matches(text, word, RegexOptions.IgnoreCase).Count;
                    if (count > 0)
                    {
                        contains = true;
                        replacements += count;
                        text = Regex.Replace(text, word, "*******", RegexOptions.IgnoreCase);
                    }
                }

                if (contains)
                {
                    Directory.CreateDirectory(outputFolder);

                    var fileName = Path.GetFileName(filePath);

                    var copyPath = Path.Combine(outputFolder, fileName);
                    File.Copy(filePath, copyPath, true);

                    var cleanPath = Path.Combine(outputFolder, $"clean_{fileName}");
                    File.WriteAllText(cleanPath, text);

                    ReportService.AddEntry(filePath, replacements, forbiddenWords, text);

                }
            }
            catch { }
        }

        public void Pause() => _pauseEvent.Reset();
        public void Resume() => _pauseEvent.Set();
        public void Stop() => _cts.Cancel();
    }

}
