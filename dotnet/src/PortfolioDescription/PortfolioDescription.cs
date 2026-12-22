using Security.AccessTokenHandling;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace UShell {

  [DebuggerDisplay("{ApplicationTitle}")]
  public class PortfolioDescription {

    /// <summary>
    /// Application Title
    /// </summary>
    public string ApplicationTitle { get; set; } = "Web-Frontend";

    public string LogoUrlLight { get; set; } = null;

    public string LogoUrlDark { get; set; } = null;

    /// <summary>
    /// the workspace, where the ushell will tread as landing location
    /// </summary>
    public string LandingWorkspaceName { get; set; } = "dashboard";

    /// <summary>
    /// '00000000-0000-0000-0000-000000000000' means DISABLED - NO LOGIN REQUIRED!!!
    /// </summary>
    public string PrimaryUiTokenSourceUid { get; set; } = "00000000-0000-0000-0000-000000000000";

    public AuthenticatedAccessDescription AuthenticatedAccess { get; set; } = new AuthenticatedAccessDescription();

    public AnonymousAccessDescription AnonymousAccess { get; set; } = new AnonymousAccessDescription();

    /// <summary>
    /// OAuth configuration structure
    /// </summary>
    public Dictionary<string, AuthTokenConfig> AuthTokenConfigs { get; set; } = null;

    /// <summary>
    /// The fixpoint when resolving a relative URL provided for this value is the
    /// (portfolio.json)-url where the current PortfolioDescription was loaded from.
    /// </summary>
    public string CiDescriptionUrl { get; set; } = null;

    /// <summary>
    /// The fixpoint when resolving a relative URL provided for this value is the
    /// (portfolio.json)-url where the current PortfolioDescription was loaded from.
    /// </summary>
    public string LegalContactMdUrl { get; set; } = null;

    /// <summary>
    /// The fixpoint when resolving a relative URL provided for this value is the
    /// (portfolio.json)-url where the current PortfolioDescription was loaded from.
    /// </summary>
    public string UserAgreementMdUrl { get; set; } = null;

    /// <summary>
    /// The Version string is used when persisting the agreement state.
    /// If it is not equal to the persisted agreement state, then the UI
    /// will force the user to re-agree!
    /// </summary>
    public string UserAgreementVersion { get; set; } = null;

    public ApplicationScopeEntry[] ApplicationScope { get; set; } = null;

    /// <summary>
    /// inital runtimtags -> !Tag ist also possible
    /// </summary>
    public string[] IntialRuntimeTags { get; set; } = null;

    /// <summary>
    /// The fixpoint when resolving relative URLs provided for this array is the
    /// (portfolio.json)-url where the current PortfolioDescription was loaded from.
    /// Usually, a relative module URL looks like this: "myModule/module.json"
    /// </summary>
    public string[] ModuleDescriptionUrls { get; set; } = new string[] { };

    /// <summary>
    /// Tags of the portfolio for the portfolio index (e.g. { "area": "Sales" }), which a portfolio
    /// chooser can filter by.
    /// </summary>
    public Dictionary<string, string> PortfolioTags { get; set; } = null;

    public static PortfolioDescription Build(string applicationTitle, Action<PortfolioDescription> customizingMethod = null) {
      var instance = new PortfolioDescription { ApplicationTitle  = applicationTitle };
      if(customizingMethod != null) customizingMethod.Invoke(instance);
      return instance;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static PortfolioDescription FromEmbeddedResFile(string fileNameWithNamespace, Assembly assembly = null) {
      if(assembly == null) assembly = Assembly.GetCallingAssembly();
      using (Stream stream = assembly.GetManifestResourceStream(fileNameWithNamespace)) {
        if (stream == null) {
          throw new Exception($"Embedded resource '{fileNameWithNamespace}' not found.");
        }
        using (StreamReader reader = new StreamReader(stream)) {
          string rawJson = reader.ReadToEnd();
          return Newtonsoft.Json.JsonConvert.DeserializeObject<PortfolioDescription>(rawJson);
        }
      }
    }

  }

}
