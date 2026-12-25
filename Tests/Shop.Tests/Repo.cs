namespace Shop.Tests;

static class Repo
{
    public static readonly string Root = Find();
    static string Find()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "Game", "Assets"))) return d.FullName;
        throw new DirectoryNotFoundException("Repository root not found");
    }
}
