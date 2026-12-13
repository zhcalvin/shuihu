using NUnit.Framework;
using Trailer.Media;

namespace Trailer.Tests;

public class CardsTests
{
    [Test]
    public void Caption_IsEscapedAndStyled()
    {
        string html = Cards.CaptionHtml("story", "水泊<梁山>", "八百里 & 水", "/fonts/a.otf");
        StringAssert.Contains("class=\"story\"", html);
        StringAssert.Contains("水泊&lt;梁山&gt;", html);
        StringAssert.Contains("八百里 &amp; 水", html);
        StringAssert.Contains("url('file:///fonts/a.otf')", html);
        StringAssert.Contains("background: transparent", html);
    }

    [Test]
    public void LabelText()
    {
        Assert.That(Cards.LabelText("live"), Is.EqualTo("实机画面"));
        Assert.That(Cards.LabelText("ai"), Is.EqualTo("AI 生成画面"));
        Assert.Throws<ArgumentException>(() => Cards.LabelText("other"));
    }

    [Test]
    public void UnknownStyle_Throws() =>
        Assert.Throws<ArgumentException>(() => Cards.CaptionHtml("comic", "x", null, "/f.otf"));

    [Test]
    public void ChromeCommand_IsHeadlessTransparent1080p()
    {
        var args = Cards.ChromeArgs("/tmp/a.html", "/tmp/a.png");
        Assert.That(args, Does.Contain("--headless=new"));
        Assert.That(args, Does.Contain("--window-size=1920,1080"));
        Assert.That(args, Does.Contain("--default-background-color=00000000"));
        Assert.That(args, Does.Contain("--screenshot=/tmp/a.png"));
        Assert.That(args[^1], Is.EqualTo("file:///tmp/a.html"));
    }
}

public class CoverTests
{
    [Test]
    public void Cover_PutsTheTextOverAGameFrame_InsideTheFourByThreeCrop()
    {
        string html = Cards.CoverHtml("/f.otf", "/logo.png", "/frame.png", "国风格斗 · 实机演示", "momoyu.ltd", "即将开源 & 上架");
        StringAssert.Contains("url('file:///frame.png')", html);
        StringAssert.Contains("file:///logo.png", html);
        StringAssert.Contains("国风格斗 · 实机演示", html);
        StringAssert.Contains("即将开源 &amp; 上架", html);
        StringAssert.Contains("left: 280px", html); // Bilibili also shows covers cropped to 4:3 (x 240..1680)
    }
}
