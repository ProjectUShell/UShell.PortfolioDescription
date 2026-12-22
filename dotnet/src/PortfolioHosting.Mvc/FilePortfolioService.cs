using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace UShell {

  /// <summary>
  /// <see cref="IPortfolioService"/> on a folder, read on every call: what the designer saves there
  /// (<see cref="FilePortfolioRepository"/> on the same folder) is delivered by the next request.
  /// <list type="bullet">
  ///   <item>portfolios: '{name}.portfolio.json' directly in the folder</item>
  ///   <item>modules: '{key}/module.json' or '{key}.module.json'</item>
  ///   <item>index: all portfolios of the folder; label = 'applicationTitle', tags = 'portfolioTags'</item>
  /// </list>
  /// </summary>
  public sealed class FilePortfolioService : IPortfolioService {

    private const string PortfolioEnding = ".portfolio.json";

    private static readonly Regex _SafeName = new Regex(@"^[\w\-][\w.\-]*$", RegexOptions.Compiled);

    private readonly string _Root;

    public FilePortfolioService(string folder) {
      if (string.IsNullOrWhiteSpace(folder)) {
        throw new ArgumentException("No folder.", nameof(folder));
      }
      _Root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
    }

    public string Root => _Root;

    public PortfolioEntry[] GetPortfolioIndex() {
      if (!Directory.Exists(_Root)) {
        return new PortfolioEntry[0];
      }
      List<PortfolioEntry> entries = new List<PortfolioEntry>();
      foreach (string file in Directory.EnumerateFiles(_Root, "*" + PortfolioEnding).OrderBy((f) => f, StringComparer.OrdinalIgnoreCase)) {
        string fileName = Path.GetFileName(file);
        IndexFields portfolio = ReadIndexFields(file);
        string title = portfolio?.ApplicationTitle;
        Dictionary<string, string> tags = portfolio?.PortfolioTags != null
          ? new Dictionary<string, string>(portfolio.PortfolioTags)
          : new Dictionary<string, string>();
        entries.Add(new PortfolioEntry {
          Label = string.IsNullOrWhiteSpace(title) ? fileName.Substring(0, fileName.Length - PortfolioEnding.Length) : title,
          PortfolioUrl = fileName,
          Tags = tags
        });
      }
      return entries.ToArray();
    }

    /// <summary> 'foo', 'foo.portfolio' and 'foo.portfolio.json' are all 'foo.portfolio.json'; null if there is none </summary>
    /// <exception cref="JsonException">the file is no valid portfolio</exception>
    public PortfolioDescription GetPortfolioDescription(string portfolioName) {
      string name = PortfolioNameOf(portfolioName);
      string json = name == null ? null : this.ReadText(name + PortfolioEnding);
      return json == null ? null : JsonConvert.DeserializeObject<PortfolioDescription>(json);
    }

    /// <summary> '{key}/module.json' or '{key}.module.json'; null if there is none </summary>
    /// <exception cref="JsonException">the file is no valid module description</exception>
    public ModuleDescription GetModuleDescription(string moduleScopingKey) {
      string key = StripEnding(moduleScopingKey, ".json");
      if (key == null || !_SafeName.IsMatch(key)) {
        return null;
      }
      string json = this.ReadText(Path.Combine(key, "module.json")) ?? this.ReadText(key + ".module.json");
      return json == null ? null : JsonConvert.DeserializeObject<ModuleDescription>(json);
    }

    /// <summary> 'foo', 'foo.portfolio' and 'foo.portfolio.json' are all 'foo'; null for unsafe names </summary>
    internal static string PortfolioNameOf(string portfolioName) {
      string name = StripEnding(StripEnding(portfolioName, ".json"), ".portfolio");
      return name != null && _SafeName.IsMatch(name) ? name : null;
    }

    private static string StripEnding(string name, string ending) {
      if (name == null) {
        return null;
      }
      name = name.Trim();
      return name.EndsWith(ending, StringComparison.OrdinalIgnoreCase) ? name.Substring(0, name.Length - ending.Length) : name;
    }

    private string ReadText(string relative) {
      string full = Path.GetFullPath(Path.Combine(_Root, relative));
      if (!full.StartsWith(_Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)) {
        return null;
      }
      return File.ReadAllText(full, Encoding.UTF8);
    }

    /// <summary>
    /// what the index takes from a portfolio file - as it is in the file (a PortfolioDescription would
    /// put its defaults in, e.g. the title 'Web-Frontend')
    /// </summary>
    private sealed class IndexFields {
      public string ApplicationTitle { get; set; }
      public Dictionary<string, string> PortfolioTags { get; set; }
    }

    private static IndexFields ReadIndexFields(string file) {
      try {
        return JsonConvert.DeserializeObject<IndexFields>(File.ReadAllText(file, Encoding.UTF8));
      }
      catch (JsonException) {
        return null;
      }
      catch (IOException) {
        return null;
      }
    }

  }

}
