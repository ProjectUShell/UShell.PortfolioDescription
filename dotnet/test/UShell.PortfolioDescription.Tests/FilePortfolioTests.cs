using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.Json.Nodes;

namespace UShell.Tests {

  [TestClass]
  public sealed class FilePortfolioTests {

    private static string NewFolder() {
      string folder = Path.Combine(Path.GetTempPath(), "ushell-portfolio-tests", Guid.NewGuid().ToString("N"));
      Directory.CreateDirectory(folder);
      return folder;
    }

    private static PortfolioRepositoryError ErrorOf(Action action) {
      try {
        action();
      }
      catch (PortfolioRepositoryException ex) {
        return ex.Error;
      }
      Assert.Fail("No PortfolioRepositoryException.");
      return 0;
    }

    [TestMethod]
    public void Repository_CreatesReadsSavesWithVersions() {
      string folder = NewFolder();
      IPortfolioRepository repo = new FilePortfolioRepository(folder);

      string v1 = repo.Create("app.portfolio.json", "{\"applicationTitle\":\"App\"}");
      repo.Create("mods/stock/module.json", "{}");
      repo.Create("look.ci.json", "{}");
      repo.Create("other.json", "{}");
      Assert.AreEqual(PortfolioRepositoryError.Conflict, ErrorOf(() => repo.Create("app.portfolio.json", "{}")));

      DescriptionFileInfo[] files = repo.List();
      CollectionAssert.AreEqual(
        new[] { "app.portfolio.json", "look.ci.json", "mods/stock/module.json", "other.json" },
        files.Select((f) => f.Path).ToArray()
      );
      CollectionAssert.AreEqual(
        new[] { DescriptionFileKind.Portfolio, DescriptionFileKind.Ci, DescriptionFileKind.Module, DescriptionFileKind.Json },
        files.Select((f) => f.Kind).ToArray()
      );

      DescriptionFile read = repo.Read("app.portfolio.json");
      Assert.AreEqual(v1, read.Version);
      Assert.AreEqual("{\"applicationTitle\":\"App\"}", read.Content);

      string v2 = repo.Save("app.portfolio.json", "{\"applicationTitle\":\"App 2\"}", v1);
      Assert.AreNotEqual(v1, v2);
      // a stale version writes nothing
      Assert.AreEqual(PortfolioRepositoryError.Conflict, ErrorOf(() => repo.Save("app.portfolio.json", "{}", v1)));
      Assert.AreEqual("{\"applicationTitle\":\"App 2\"}", File.ReadAllText(Path.Combine(folder, "app.portfolio.json")));
      Assert.AreEqual(PortfolioRepositoryError.Invalid, ErrorOf(() => repo.Save("app.portfolio.json", "{}", "")));
      Assert.AreEqual(PortfolioRepositoryError.NotFound, ErrorOf(() => repo.Read("none.json")));
      Assert.IsFalse(Directory.EnumerateFiles(folder, "*.tmp").Any());
    }

    [TestMethod]
    public void Repository_RenamesRemovesIntoTrashAndReadsPictures() {
      string folder = NewFolder();
      IPortfolioRepository repo = new FilePortfolioRepository(folder);
      repo.Create("a.portfolio.json", "{}");
      repo.Create("b.portfolio.json", "{}");

      Assert.AreEqual(PortfolioRepositoryError.Conflict, ErrorOf(() => repo.Rename("a.portfolio.json", "b.portfolio.json")));
      repo.Rename("a.portfolio.json", "sub/c.portfolio.json");
      Assert.IsTrue(File.Exists(Path.Combine(folder, "sub", "c.portfolio.json")));

      string trash = repo.Remove("b.portfolio.json");
      StringAssert.StartsWith(trash, ".trash/");
      Assert.IsTrue(File.Exists(Path.Combine(folder, trash)));
      // the trash is no part of the list
      CollectionAssert.AreEqual(new[] { "sub/c.portfolio.json" }, repo.List().Select((f) => f.Path).ToArray());

      File.WriteAllBytes(Path.Combine(folder, "logo.png"), new byte[] { 1, 2, 3 });
      CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, repo.ReadPicture("logo.png"));
      Assert.AreEqual(PortfolioRepositoryError.Invalid, ErrorOf(() => repo.ReadPicture("a.portfolio.json")));
    }

    [TestMethod]
    public void Repository_RefusesPathsOutsideAndOtherFiles() {
      string folder = NewFolder();
      IPortfolioRepository repo = new FilePortfolioRepository(Path.Combine(folder, "store"));
      File.WriteAllText(Path.Combine(folder, "secret.json"), "{}");
      foreach (string path in new[] { "../secret.json", "..\\secret.json", "a/../../secret.json", "/abs.json", "C:/x.json", "x.txt", "bin/x.json", "node_modules/x.json", ".trash/x.json", "", " " }) {
        Assert.AreEqual(PortfolioRepositoryError.Invalid, ErrorOf(() => repo.Read(path)), path);
        Assert.AreEqual(PortfolioRepositoryError.Invalid, ErrorOf(() => repo.Create(path, "{}")), path);
      }
      Assert.AreEqual("{}", File.ReadAllText(Path.Combine(folder, "secret.json")));
    }

    [TestMethod]
    public void Service_ReadsTheFolderOnEveryCall() {
      string folder = NewFolder();
      FilePortfolioService service = new FilePortfolioService(folder);
      Assert.AreEqual(0, service.GetPortfolioIndex().Length);

      File.WriteAllText(Path.Combine(folder, "default.portfolio.json"), "{\"applicationTitle\":\"Demo\",\"portfolioTags\":{\"area\":\"Sales\",\"n\":\"1\"}}");
      File.WriteAllText(Path.Combine(folder, "plain.portfolio.json"), "{}");
      File.WriteAllText(Path.Combine(folder, "broken.portfolio.json"), "{ no json");
      Directory.CreateDirectory(Path.Combine(folder, "stock"));
      File.WriteAllText(Path.Combine(folder, "stock", "module.json"), "{\"moduleScopingKey\":\"stock\"}");
      File.WriteAllText(Path.Combine(folder, "orders.module.json"), "{\"moduleScopingKey\":\"orders\"}");

      PortfolioEntry[] index = service.GetPortfolioIndex();
      CollectionAssert.AreEqual(new[] { "broken", "Demo", "plain" }, index.Select((e) => e.Label).ToArray());
      CollectionAssert.AreEqual(new[] { "broken.portfolio.json", "default.portfolio.json", "plain.portfolio.json" }, index.Select((e) => e.PortfolioUrl).ToArray());
      Assert.AreEqual("Sales", index[1].Tags["area"]);
      Assert.AreEqual("1", index[1].Tags["n"]);

      foreach (string name in new[] { "default", "default.portfolio", "default.portfolio.json" }) {
        Assert.AreEqual("Demo", service.GetPortfolioDescription(name).ApplicationTitle, name);
      }
      Assert.IsNull(service.GetPortfolioDescription("none"));
      Assert.IsNull(service.GetPortfolioDescription("../default"));
      Assert.IsNull(service.GetPortfolioDescription("..\\default"));
      Assert.AreEqual("stock", service.GetModuleDescription("stock").ModuleScopingKey);
      Assert.AreEqual("orders", service.GetModuleDescription("orders").ModuleScopingKey);
      Assert.IsNull(service.GetModuleDescription("../stock"));

      // a change is there at once
      File.WriteAllText(Path.Combine(folder, "default.portfolio.json"), "{\"applicationTitle\":\"Changed\"}");
      Assert.AreEqual("Changed", service.GetPortfolioDescription("default").ApplicationTitle);
      Assert.AreEqual("Changed", service.GetPortfolioIndex()[1].Label);
    }

    [TestMethod]
    public async Task Controller_DeliversTheFilesOfTheFolder() {
      string folder = NewFolder();
      File.WriteAllText(Path.Combine(folder, "default.portfolio.json"), "{\"applicationTitle\":\"Demo\",\"portfolioTags\":{\"area\":\"Sales\"}}");
      Directory.CreateDirectory(Path.Combine(folder, "stock"));
      File.WriteAllText(Path.Combine(folder, "stock", "module.json"), "{\"moduleScopingKey\":\"stock\"}");

      WebApplicationBuilder builder = WebApplication.CreateBuilder();
      builder.WebHost.UseTestServer();
      builder.Services.AddControllerForUShellPortfolioService(new FilePortfolioService(folder));
      await using WebApplication app = builder.Build();
      app.MapControllers();
      await app.StartAsync();
      HttpClient client = app.GetTestClient();

      HttpResponseMessage portfolio = await client.GetAsync("/default.portfolio.json");
      Assert.AreEqual(HttpStatusCode.OK, portfolio.StatusCode);
      JsonObject body = JsonNode.Parse(await portfolio.Content.ReadAsStringAsync())!.AsObject();
      Assert.AreEqual("Demo", (string)body["applicationTitle"]!);
      Assert.AreEqual("Sales", (string)body["portfolioTags"]!["area"]!);

      JsonObject module = JsonNode.Parse(await client.GetStringAsync("/stock/module.json"))!.AsObject();
      Assert.AreEqual("stock", (string)module["moduleScopingKey"]!);

      Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync("/none.portfolio.json")).StatusCode);

      // a change is delivered at once
      File.WriteAllText(Path.Combine(folder, "default.portfolio.json"), "{\"applicationTitle\":\"Changed\"}");
      Assert.AreEqual("Changed", (string)JsonNode.Parse(await client.GetStringAsync("/default.portfolio.json"))!["applicationTitle"]!);

      JsonArray index = JsonNode.Parse(await client.GetStringAsync("/portfolioindex.json"))!.AsArray();
      Assert.AreEqual("default.portfolio.json", (string)index[0]!["portfolioUrl"]!);
    }

  }

}
