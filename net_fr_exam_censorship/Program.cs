using net_fr_exam_censorship.Service;
using System.Threading;
using System.Windows;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;


namespace net_fr_exam_censorship
{
    public class Program
    {
        private static Mutex _mutex;
        private static ScannerService _scanner;
        static async Task Main(string[] args)
        {
            bool createdNew;

            _mutex = new Mutex(true, "ForbiddenWordsScannerApp", out createdNew);

            if (!createdNew)
            {
                Console.WriteLine("Program already running!");
                return;
            }

            _scanner = new ScannerService();

            _scanner.ProgressChanged += percent =>
            {
                Console.Write($"\rProgress: {percent}%   ");
            };

            Console.WriteLine("Enter forbidden words (comma separated):");
            var input = Console.ReadLine();
            var words = input.Split(',');

            Console.WriteLine("Enter output folder path:");
            var output = Console.ReadLine();

            var task = _scanner.StartAsync(words.ToList(), output);

            // Keyboard control thread
            Task.Run(() =>
            {
                while (true)
                {
                    var key = Console.ReadKey(true).Key;

                    if (key == ConsoleKey.P)
                    {
                        _scanner.Pause();
                        Console.WriteLine("\nPaused");
                    }
                    else if (key == ConsoleKey.R)
                    {
                        _scanner.Resume();
                        Console.WriteLine("\nResumed");
                    }
                    else if (key == ConsoleKey.S)
                    {
                        _scanner.Stop();
                        Console.WriteLine("\nStopped");
                        break;
                    }
                }
            });

            await task;

            Console.WriteLine("\nDone.");

            Console.ReadKey();
        }
    }
}
