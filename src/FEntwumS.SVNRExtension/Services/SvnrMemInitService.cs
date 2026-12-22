using Avalonia.Media;
using FEntwumS.SVNRExtension.Asm;
using FEntwumS.SVNRExtension.Asm.Entities;
using Microsoft.Extensions.Logging;
using OneWare.Essentials.Models;
using OneWare.Essentials.Services;
using OneWare.UniversalFpgaProjectSystem.Models;

namespace FEntwumS.SVNRExtension.Services;

/// <summary>
/// Erzeugt aus einer .asm die mem_init_package.vhd des Projekts, damit das Programm ohne
/// Hardware simuliert werden kann.
/// </summary>
public sealed class SvnrMemInitService(IOutputService outputService, ILogger logger)
{
    public const string PackageFileName = "mem_init_package.vhd";

    private const string BuildDirectoryName = "build";

    public async Task<bool> GenerateAsync(IProjectFile file)
    {
        if (file.Root is not UniversalFpgaProjectRoot project)
        {
            outputService.WriteLine($"{file.Name} is not part of an FPGA project.", Brushes.Red);
            return false;
        }

        try
        {
            outputService.WriteLine($"Assemble {file.RelativePath}...");

            SvnrProgram program;
            using (var reader = new StreamReader(file.FullPath))
            {
                program = SvnrAssembler.Assemble(reader);
            }

            foreach (var diagnostic in program.Diagnostics)
                outputService.WriteLine(diagnostic.ToString(),
                    diagnostic.Severity == AssemblySeverity.Error ? Brushes.Red : Brushes.Yellow);

            // Erst schreiben, wenn das Assemblieren durch ist: ein Tippfehler in der .asm laesst
            // das bisherige Package unangetastet.
            var packagePath = FindPackage(project.FullPath);
            await File.WriteAllTextAsync(packagePath, VhdlMemoryImage.Create(program));

            outputService.WriteLine($"{Path.GetRelativePath(project.FullPath, packagePath)} updated.");
            return true;
        }
        catch (Exception exception)
        {
            outputService.WriteLine($"Generating {PackageFileName} failed: {exception.Message}", Brushes.Red);
            logger.Error(exception.Message, exception);
            return false;
        }
    }

    private static string FindPackage(string projectDirectory)
    {
        var buildDirectory = Path.Combine(projectDirectory, BuildDirectoryName) + Path.DirectorySeparatorChar;

        var candidates = Directory
            .GetFiles(projectDirectory, PackageFileName, SearchOption.AllDirectories)
            .Where(path => !path.StartsWith(buildDirectory, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return candidates.Count switch
        {
            1 => candidates[0],
            0 => throw new FileNotFoundException($"The project contains no {PackageFileName}."),
            // Raten hiesse, womoeglich die falsche Datei zu ueberschreiben.
            _ => throw new InvalidOperationException(
                $"The project contains more than one {PackageFileName}: " +
                string.Join(", ", candidates.Select(path => Path.GetRelativePath(projectDirectory, path))))
        };
    }
}
