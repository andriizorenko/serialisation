using System.Text;
using Homework.IO.Core;

namespace Homework.IO.Tests;

public class CoreTests
{
    [Fact]
    public void NormalizeText_RemovesTrailingSpaces_AndUnifiesNewLines()
    {
        var input = "one   \r\ntwo\t\nthree  ";
        var result = TextFileNormalizer.NormalizeText(input, "\n");

        Assert.Equal("one\ntwo\nthree", result.Text);
        Assert.Equal(3, result.LineCount);
        Assert.Equal(6, result.RemovedTrailingSpaces);
    }

    [Fact]
    public void ProductReader_ReadsVersion1_WithDefaultCategory()
    {
        var path = Path.GetTempFileName();
        ProductBinaryStore.Write(path, [new Product(1, 10, "Item")], 1);

        var products = ProductBinaryStore.Read(path);

        Assert.Single(products);
        Assert.Equal("(none)", products[0].Category);
        File.Delete(path);
    }

    [Fact]
    public void UserProfileValidation_FailsForEmptyEmail()
    {
        var profile = new UserProfile { FullName = "Test", Email = "" };
        var result = UserProfileJsonStore.Validate(profile);

        Assert.False(result.Success);
    }

    [Fact]
    public void ConfigUpdater_CreatesNewFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "appsettings.txt");

        var result = ConfigUpdater.UpdateAtomically(path, new Dictionary<string, string> { ["A"] = "1", ["B"] = "2", ["C"] = "3" });

        Assert.True(result.Success);
        Assert.True(File.Exists(path));
        var text = File.ReadAllText(path, Encoding.UTF8);
        Assert.Contains("A=1", text);
        Directory.Delete(dir, true);
    }
}
