using System;

namespace UShell {

  /// <summary>
  /// Where the portfolio designer reads and writes its files: portfolios ('*.portfolio.json'), module
  /// descriptions ('*.module.json', '.../module.json'), CI descriptions ('*.ci.json') and other JSON
  /// files, plus the pictures they name. Paths are relative to the store, with '/' as separator.
  /// The read side of the same files for the shell is the <see cref="IPortfolioService"/>.
  /// (The .NET counterpart of 'DesignerStore' of the designer.)
  /// </summary>
  public interface IPortfolioRepository {

    /// <summary> where the files are (for display) </summary>
    string Root { get; }

    /// <summary> all JSON files of the store </summary>
    DescriptionFileInfo[] List();

    /// <summary> a file with the version it was read in </summary>
    /// <exception cref="PortfolioRepositoryException">NotFound, Invalid</exception>
    DescriptionFile Read(string path);

    /// <summary> creates a file; returns its version </summary>
    /// <exception cref="PortfolioRepositoryException">Conflict when the file exists, Invalid</exception>
    string Create(string path, string content);

    /// <summary> saves a file; returns its new version </summary>
    /// <param name="path"></param>
    /// <param name="content"></param>
    /// <param name="version">the version that was read: when the file was changed or deleted since, nothing is written</param>
    /// <exception cref="PortfolioRepositoryException">Conflict, Invalid</exception>
    string Save(string path, string content, string version);

    /// <exception cref="PortfolioRepositoryException">NotFound, Conflict when the target exists, Invalid</exception>
    void Rename(string fromPath, string toPath);

    /// <summary> removes a file (the file implementation moves it into a trash folder); returns where it went, if anywhere </summary>
    /// <exception cref="PortfolioRepositoryException">NotFound, Invalid</exception>
    string Remove(string path);

    /// <summary> a picture of the store (png, jpg, jpeg, gif, webp, svg, ico), read only </summary>
    /// <exception cref="PortfolioRepositoryException">NotFound, Invalid</exception>
    byte[] ReadPicture(string path);

  }

  public enum DescriptionFileKind {
    Json = 0,
    Portfolio = 1,
    Module = 2,
    Ci = 3
  }

  public class DescriptionFileInfo {

    /// <summary> relative to the store, '/' as separator </summary>
    public string Path { get; set; }

    public DescriptionFileKind Kind { get; set; }

    public long Size { get; set; }

    public DateTime ModifiedUtc { get; set; }

    /// <summary> the kind of a file by its name </summary>
    public static DescriptionFileKind KindOf(string path) {
      string name = (path ?? string.Empty).Replace('\\', '/');
      int slash = name.LastIndexOf('/');
      if (slash >= 0) {
        name = name.Substring(slash + 1);
      }
      if (name.EndsWith(".portfolio.json", StringComparison.Ordinal)) return DescriptionFileKind.Portfolio;
      if (name.EndsWith(".ci.json", StringComparison.Ordinal)) return DescriptionFileKind.Ci;
      if (name == "module.json" || name.EndsWith(".module.json", StringComparison.Ordinal)) return DescriptionFileKind.Module;
      return DescriptionFileKind.Json;
    }

  }

  public class DescriptionFile {

    /// <summary> relative to the store, '/' as separator </summary>
    public string Path { get; set; }

    public string Content { get; set; }

    /// <summary> changes whenever the file changes; saving needs the version that was read </summary>
    public string Version { get; set; }

  }

  public enum PortfolioRepositoryError {
    /// <summary> path or content not allowed (HTTP 400) </summary>
    Invalid = 400,
    /// <summary> (HTTP 404) </summary>
    NotFound = 404,
    /// <summary> someone else changed, created or deleted the file (HTTP 409) </summary>
    Conflict = 409
  }

  public class PortfolioRepositoryException : Exception {

    public PortfolioRepositoryError Error { get; }

    public PortfolioRepositoryException(PortfolioRepositoryError error, string message) : base(message) {
      this.Error = error;
    }

  }

}
