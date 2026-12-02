using System.Text;
using System.Text.RegularExpressions;
using YouTbDownloader.Conversor.Entities.Interfaces;

namespace YouTbDownloader.application;

public partial class Application
{
    private readonly IYtDlpService _ytDlpService;
    private readonly ICommandExecute _commandExecute;
    private readonly IYtDlpSetupService _ytDlpSetupService;
    const string APP_NAME = "YouTbDownloader";

    public Application(IYtDlpService ytDlpService, ICommandExecute commandExecute, IYtDlpSetupService ytDlpSetupService)
    {
        _ytDlpService = ytDlpService;
        _commandExecute = commandExecute;
        _ytDlpSetupService = ytDlpSetupService;
    }

    public void Run()
    {
        try
        {
            Console.WriteLine("Inicializando ambiente");
            var pathYtDlp = _ytDlpService.DownloadAndSetup();
            var pathffmpeg = _ytDlpSetupService.DownloadFfMgeg();
            var outputPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), APP_NAME);

            if (!Directory.Exists(outputPath))
                Directory.CreateDirectory(outputPath);

            var listaUrls = new[]
            {
                "https://music.youtube.com/watch?v=B71EQIeSpYw&drli=1",
                "https://music.youtube.com/watch?v=-mtmRsmmjB0&drli=1",
                "https://music.youtube.com/watch?v=r_UWSvt8fKU&drli=1",
                "https://music.youtube.com/watch?v=ZxlFCtFYAp0&drli=1",
                "https://music.youtube.com/watch?v=tw4W7nXX0qY&drli=1",
                "https://music.youtube.com/watch?v=nxektq6g06M&drli=1",
                "https://music.youtube.com/watch?v=xQr-5PiEOVM&drli=1",
            };

            var listaTasks = new List<Task>();
            var semaphore = new SemaphoreSlim(2);
            foreach (var videoUrl in listaUrls)
            {
                var task = Task.Run(async () =>
                {
                    try
                    {
                        await semaphore.WaitAsync();
                        Console.WriteLine("Obtendo informações do vídeo");
                        
                        var titulo = _ytDlpService.GetVideoTitle(pathYtDlp, videoUrl);
                        Console.WriteLine($"Baixando vídeo {titulo}");

                        var guid = Guid.NewGuid();
                        var completePath = $"{outputPath}/{guid}.mp3";
                        var command = $"{pathYtDlp} --ffmpeg-location {pathffmpeg} -x --audio-format mp3 -o \"{completePath}\" \"{videoUrl}\"";
                        var (_, error, exitCode) = _commandExecute.RunCommand(command);

                        if (exitCode != 0)
                        {
                            if (!string.IsNullOrEmpty(error))
                                Console.WriteLine($"Error: {error}");

                            Console.WriteLine($"O comando falhou com código de saída {exitCode}");
                            return;
                        }
                        
                        var newName = Path.Combine(outputPath, $"{NormalizeString(titulo)}.mp3");
                        File.Move(completePath, newName, true);

                        Console.WriteLine($"Áudio salvo em: {outputPath}");
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine(e.Message);
                        throw;
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });

                listaTasks.Add(task);
            }

            Task.WaitAll(listaTasks.ToArray());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro: {ex.Message}");
        }
    }

    private string NormalizeString(string texto)
    {
        var sanitized = MyRegex().Replace(texto.Trim(), " ");
        var normalized = sanitized.Normalize(NormalizationForm.FormC);
        var invalidChars = Path.GetInvalidFileNameChars();
        var safeName = new string(normalized
            .Where(character => !char.IsControl(character) && !invalidChars.Contains(character))
            .ToArray());

        return safeName.Trim();
    }

    [GeneratedRegex(@"[\\\""'\|/]")]
    private static partial Regex MyRegex();
}