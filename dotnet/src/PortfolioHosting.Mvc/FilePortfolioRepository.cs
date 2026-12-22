using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace UShell {

  /// <summary>
  /// <see cref="IPortfolioRepository"/> on a folder (e.g. a folder of the own project, so that what the
  /// designer saves lands in the sources): same rules as the dev server of the designer
  /// (ushell-designer/server/fileStore.js) - only JSON files, nothing outside the folder, no 'bin', 'obj',
  /// 'node_modules', '.git' ..., versions against overwriting, removed files go to '.trash'.
  /// </summary>
  public sealed class FilePortfolioRepository : IPortfolioRepository {

    private const int MaxDepth = 5;
    private const int MaxSize = 5 * 1024 * 1024;

    private static readonly HashSet<string> _SkippedFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
      "node_modules", "bin", "obj", ".git", ".vs", ".trash", "dist"
    };

    internal static readonly string[] PictureEndings = { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".ico" };

    private static readonly UTF8Encoding _Utf8 = new UTF8Encoding(false);

    private readonly string _Root;

    public FilePortfolioRepository(string folder) {
      if (string.IsNullOrWhiteSpace(folder)) {
        throw new ArgumentException("No folder.", nameof(folder));
      }
      _Root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
      Directory.CreateDirectory(_Root);
    }

    public string Root => _Root;

    /// <summary> version of a content: first 16 hex digits of its SHA-1 </summary>
    public static string VersionOf(byte[] content) {
      return Convert.ToHexString(SHA1.HashData(content)).Substring(0, 16).ToLowerInvariant();
    }

    public DescriptionFileInfo[] List() {
      List<DescriptionFileInfo> files = new List<DescriptionFileInfo>();
      this.Walk(_Root, "", 0, files);
      return files.OrderBy((f) => f.Path, StringComparer.Ordinal).ToArray();
    }

    private void Walk(string dir, string prefix, int depth, List<DescriptionFileInfo> files) {
      if (depth > MaxDepth) {
        return;
      }
      foreach (FileSystemInfo entry in new DirectoryInfo(dir).EnumerateFileSystemInfos()) {
        if (entry.LinkTarget != null) {
          continue;
        }
        string relative = prefix + entry.Name;
        if (entry is DirectoryInfo) {
          if (!_SkippedFolders.Contains(entry.Name) && !entry.Name.StartsWith(".")) {
            this.Walk(entry.FullName, relative + "/", depth + 1, files);
          }
        }
        else if (entry is FileInfo file && file.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {
          files.Add(new DescriptionFileInfo {
            Path = relative,
            Kind = DescriptionFileInfo.KindOf(relative),
            Size = file.Length,
            ModifiedUtc = file.LastWriteTimeUtc
          });
        }
      }
    }

    public DescriptionFile Read(string path) {
      string full = this.Resolve(path);
      if (!File.Exists(full)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.NotFound, $"'{path}' does not exist.");
      }
      byte[] content = File.ReadAllBytes(full);
      return new DescriptionFile { Path = Normalize(path), Content = _Utf8.GetString(content), Version = VersionOf(content) };
    }

    public string Create(string path, string content) {
      return this.Write(path, content, null);
    }

    public string Save(string path, string content, string version) {
      if (string.IsNullOrEmpty(version)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "Saving needs the version that was read.");
      }
      return this.Write(path, content, version);
    }

    private string Write(string path, string content, string version) {
      string full = this.Resolve(path);
      if (content == null) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "No content.");
      }
      byte[] bytes = _Utf8.GetBytes(content);
      if (bytes.Length > MaxSize) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "The file is too large.");
      }
      bool exists = File.Exists(full);
      if (version == null) {
        if (exists) {
          throw new PortfolioRepositoryException(PortfolioRepositoryError.Conflict, $"'{path}' exists already.");
        }
      }
      else {
        if (!exists) {
          throw new PortfolioRepositoryException(PortfolioRepositoryError.Conflict, $"'{path}' was deleted meanwhile.");
        }
        if (VersionOf(File.ReadAllBytes(full)) != version) {
          throw new PortfolioRepositoryException(PortfolioRepositoryError.Conflict, $"'{path}' was changed meanwhile.");
        }
      }
      Directory.CreateDirectory(Path.GetDirectoryName(full));
      // write next to it and replace: a crash never leaves half a file
      string temporary = full + "." + Environment.ProcessId + ".tmp";
      File.WriteAllBytes(temporary, bytes);
      try {
        File.Move(temporary, full, true);
      }
      catch (IOException) {
        // another program (virus scanner, editor) holds the file open for a moment: write it directly
        File.WriteAllBytes(full, bytes);
        File.Delete(temporary);
      }
      return VersionOf(bytes);
    }

    public void Rename(string fromPath, string toPath) {
      string source = this.Resolve(fromPath);
      string target = this.Resolve(toPath);
      if (!File.Exists(source)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.NotFound, $"'{fromPath}' does not exist.");
      }
      if (File.Exists(target)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Conflict, $"'{toPath}' exists already.");
      }
      Directory.CreateDirectory(Path.GetDirectoryName(target));
      File.Move(source, target);
    }

    public string Remove(string path) {
      string full = this.Resolve(path);
      if (!File.Exists(full)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.NotFound, $"'{path}' does not exist.");
      }
      string trash = Path.Combine(_Root, ".trash");
      Directory.CreateDirectory(trash);
      string stamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ss-fffZ");
      string target = Path.Combine(trash, stamp + "_" + Normalize(path).Replace('/', '_'));
      File.Move(full, target);
      return Path.GetRelativePath(_Root, target).Replace('\\', '/');
    }

    public byte[] ReadPicture(string path) {
      string full = this.Resolve(path, PictureEndings);
      if (!File.Exists(full)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.NotFound, "The picture does not exist.");
      }
      return File.ReadAllBytes(full);
    }

    private static string Normalize(string path) {
      return (path ?? string.Empty).Replace('\\', '/');
    }

    /// <summary>
    /// absolute path of a relative one; refuses everything outside the folder, skipped folders and other
    /// files than the given kinds
    /// </summary>
    internal string Resolve(string path, string[] endings = null) {
      endings = endings ?? new[] { ".json" };
      if (string.IsNullOrWhiteSpace(path)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "No path.");
      }
      string normalized = Normalize(path);
      string[] parts = normalized.Split('/');
      if (parts.Any((p) => p == ".." || p == "" || p == ".") || normalized.IndexOf(':') >= 0) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "Invalid path.");
      }
      if (!endings.Any((x) => normalized.EndsWith(x, StringComparison.OrdinalIgnoreCase))) {
        throw new PortfolioRepositoryException(
          PortfolioRepositoryError.Invalid, endings.Length == 1 ? "Only .json files can be edited." : "Only pictures can be shown."
        );
      }
      if (parts.Any((p) => _SkippedFolders.Contains(p))) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "This folder cannot be edited.");
      }
      string full = Path.GetFullPath(Path.Combine(_Root, normalized.Replace('/', Path.DirectorySeparatorChar)));
      if (!full.StartsWith(_Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) {
        throw new PortfolioRepositoryException(PortfolioRepositoryError.Invalid, "Invalid path.");
      }
      return full;
    }

  }

}
