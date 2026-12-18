#:property TargetFramework=net10.0
#:property PublishAot=false

// Builds markpad.ico and markpad.png from the SVG files beside this one. Run it after changing a drawing:
//
//     dotnet run src/Markpad.Application.Desktop/Assets/Icon/BuildIcon.cs
//
// Microsoft Edge draws each size at exactly that many pixels, so the small drawings, which are made pixel by pixel,
// stay sharp; this file only packs the pictures. It needs Windows and Edge, and it runs by hand, never in the build:
// the two files it writes are committed. The application project leaves this file out of its own compilation.
namespace Markpad.Icon
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Runtime.CompilerServices;
    using System.Threading.Tasks;

    /// <summary>Draws each size of Markpad's icon and writes the icon file.</summary>
    internal static class BuildIcon
    {
        /// <summary>Each size in the icon file and the drawing it comes from; Windows shows the nearest.</summary>
        private static readonly (int Size, string Source)[] Frames =
        [
            (16, "markpad-16.svg"),
            (20, "markpad-24.svg"),
            (24, "markpad-24.svg"),
            (32, "markpad.svg"),
            (40, "markpad.svg"),
            (48, "markpad.svg"),
            (64, "markpad.svg"),
            (256, "markpad.svg"),
        ];

        /// <summary>Draws every size, then writes markpad.ico and the largest size as markpad.png.</summary>
        /// <returns>A task that completes when both files are written.</returns>
        public static async Task Main()
        {
            string folder = IconFolder();
            string edge = EdgePath();
            string profile = Directory.CreateTempSubdirectory("markpad-icon-").FullName;
            List<byte[]> pictures = [];
            foreach ((int size, string source) in Frames)
            {
                pictures.Add(await DrawAsync(edge, profile, Path.Combine(folder, source), size));
            }

            await File.WriteAllBytesAsync(Path.Combine(folder, "markpad.ico"), IconFile(pictures));
            await File.WriteAllBytesAsync(Path.Combine(folder, "markpad.png"), pictures[^1]);
            await DeleteWhenFreeAsync(profile);
            Console.WriteLine($"Wrote markpad.ico ({Frames.Length} sizes) and markpad.png in {folder}");
        }

        private static string IconFolder([CallerFilePath] string path = "")
        {
            return Path.GetDirectoryName(path) ?? throw new InvalidOperationException("No folder for " + path);
        }

        private static string EdgePath()
        {
            string relative = Path.Combine("Microsoft", "Edge", "Application", "msedge.exe");
            string x86 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), relative);
            string native = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), relative);
            if (File.Exists(x86))
            {
                return x86;
            }

            return File.Exists(native) ? native : throw new FileNotFoundException("Edge is not installed.", x86);
        }

        // Draws one SVG at size by size pixels, on a transparent background, and returns the PNG.
        private static async Task<byte[]> DrawAsync(string edge, string profile, string source, int size)
        {
            string picture = Path.Combine(profile, $"{size}.png");
            string page = await WritePageAsync(profile, source, size);
            ProcessStartInfo start = new ProcessStartInfo(edge)
            {
                UseShellExecute = false,
                RedirectStandardError = true,
            };
            start.ArgumentList.Add("--headless=new");
            start.ArgumentList.Add("--disable-gpu");
            start.ArgumentList.Add("--hide-scrollbars");
            start.ArgumentList.Add("--force-device-scale-factor=1");
            start.ArgumentList.Add("--default-background-color=00000000");
            start.ArgumentList.Add($"--user-data-dir={profile}");
            start.ArgumentList.Add($"--window-size={size},{size}");
            start.ArgumentList.Add($"--screenshot={picture}");
            start.ArgumentList.Add(new Uri(page).AbsoluteUri);
            using Process edgeProcess = Process.Start(start)
                ?? throw new InvalidOperationException("Edge did not start");
            await edgeProcess.StandardError.ReadToEndAsync();
            await edgeProcess.WaitForExitAsync();
            return await ReadWhenWrittenAsync(picture);
        }

        // Deletes Edge's temporary profile once the headless browser has let go of it, which can be a few seconds after
        // the last screenshot; a profile still held after that is left in the temporary folder.
        private static async Task DeleteWhenFreeAsync(string profile)
        {
            for (int tries = 0; tries < 50; tries++)
            {
                try
                {
                    Directory.Delete(profile, recursive: true);
                    return;
                }
                catch (IOException)
                {
                    await Task.Delay(200);
                }
                catch (UnauthorizedAccessException)
                {
                    await Task.Delay(200);
                }
            }

            Console.WriteLine($"Left Edge's profile in {profile}");
        }

        // Edge's launcher can exit before the headless browser it started has written the screenshot, so this waits up
        // to 30 seconds for the file to appear and stop growing.
        private static async Task<byte[]> ReadWhenWrittenAsync(string picture)
        {
            long last = -1;
            for (int tries = 0; tries < 300; tries++)
            {
                long length = File.Exists(picture) ? new FileInfo(picture).Length : 0;
                if (length > 0 && length == last)
                {
                    return await File.ReadAllBytesAsync(picture);
                }

                last = length;
                await Task.Delay(100);
            }

            throw new TimeoutException("Edge wrote no screenshot at " + picture);
        }

        // Headless Edge can lay a page out wider than the window it was asked for (about 490 pixels at 256), and an
        // SVG opened on its own is centered in that width, so the screenshot caught only part of it. This page pins
        // the SVG to the top-left corner at exactly size by size pixels, whatever width Edge lays it out at.
        private static async Task<string> WritePageAsync(string profile, string source, int size)
        {
            string page = Path.Combine(profile, $"{size}.html");
            string picture = $"<img src=\"{new Uri(source).AbsoluteUri}\" width=\"{size}\" height=\"{size}\" "
                + "style=\"display:block;position:fixed;left:0;top:0\">";
            await File.WriteAllTextAsync(page, $"<!DOCTYPE html><html><body style=\"margin:0\">{picture}</body></html>");
            return page;
        }

        // An icon file is a header, one 16-byte entry per size, then each picture; Windows reads PNG at every size.
        private static byte[] IconFile(List<byte[]> pictures)
        {
            using MemoryStream file = new MemoryStream();
            using BinaryWriter writer = new BinaryWriter(file);
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)Frames.Length);
            int offset = 6 + (16 * Frames.Length);
            for (int index = 0; index < Frames.Length; index++)
            {
                WriteEntry(writer, Frames[index].Size, pictures[index].Length, offset);
                offset += pictures[index].Length;
            }

            pictures.ForEach(writer.Write);
            writer.Flush();
            return file.ToArray();
        }

        private static void WriteEntry(BinaryWriter writer, int size, int length, int offset)
        {
            byte side = size >= 256 ? (byte)0 : (byte)size;
            writer.Write(side);
            writer.Write(side);
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(length);
            writer.Write(offset);
        }
    }
}
