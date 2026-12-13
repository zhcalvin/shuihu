using System.Diagnostics;
using System.Text;

namespace Trailer.Media;

/// <summary>
/// Text cards drawn as HTML and photographed by headless Chrome: transparent 1920×1080 PNGs for
/// captions and on-screen labels, and the opaque title card. Text uses the game's font (思源黑体).
/// </summary>
public static class Cards
{
    private static readonly IReadOnlySet<string> Styles = new HashSet<string> { "story", "feature", "name", "info", "url", "big", "logo", "say", "cmd1", "cmd2" };

    public static string LabelText(string label) => label switch
    {
        "live" => "实机画面",
        "ai" => "AI 生成画面",
        _ => throw new ArgumentException($"unknown label '{label}'", nameof(label)),
    };

    public static string CaptionHtml(string style, string text, string? sub, string fontPath, string? logoPath = null)
    {
        if (!Styles.Contains(style)) throw new ArgumentException($"unknown caption style '{style}'", nameof(style));
        var body = new StringBuilder();
        body.Append("<div class=\"").Append(style).Append("\">");
        if (style == "logo" && logoPath != null) body.Append("<img src=\"").Append(FileUrl(logoPath)).Append("\">");
        if (sub != null && style is "story" or "feature") body.Append("<div class=\"sub\">").Append(Escape(sub)).Append("</div>");
        body.Append("<div class=\"main\">").Append(Escape(text)).Append("</div>");
        if (sub != null && style is not ("story" or "feature")) body.Append("<div class=\"sub\">").Append(Escape(sub)).Append("</div>");
        body.Append("</div>");
        return Page(fontPath, body.ToString(), transparent: true);
    }

    public static string LabelHtml(string label, string fontPath) =>
        Page(fontPath, $"<div class=\"label {label}\">{Escape(LabelText(label))}</div>", transparent: true);

    /// <summary>The title card: the logo on an ink-dark ground.</summary>
    public static string TitleHtml(string fontPath, string logoPath, string subtitle, string tagline) =>
        Page(fontPath, $"<div class=\"title\"><img src=\"{FileUrl(logoPath)}\"><div class=\"sub\">{Escape(subtitle)}</div>" +
                       $"<div class=\"tag\">{Escape(tagline)}</div></div>", transparent: false);

    /// <summary>
    /// The video cover: a game frame with the logo and selling points down the left. Bilibili also shows
    /// covers cropped to 4:3 (x 240..1680), so the text starts at 280 px.
    /// </summary>
    public static string CoverHtml(string fontPath, string logoPath, string framePath, string headline, string url, string note) =>
        Page(fontPath,
            $"<div class=\"cover\" style=\"background-image: url('{FileUrl(framePath)}')\"><div class=\"shade\"></div>" +
            $"<img class=\"clogo\" src=\"{FileUrl(logoPath)}\"><div class=\"ctext\"><div class=\"chead\">{Escape(headline)}</div>" +
            $"<div class=\"crow\"><span class=\"curl\">{Escape(url)}</span><span class=\"cnote\">{Escape(note)}</span></div></div></div>",
            transparent: false);

    public static IReadOnlyList<string> ChromeArgs(string html, string png) => new[]
    {
        "--headless=new", "--disable-gpu", "--hide-scrollbars", "--force-device-scale-factor=1",
        "--window-size=1920,1080", "--default-background-color=00000000", "--allow-file-access-from-files",
        "--screenshot=" + png, FileUrl(html),
    };

    /// <summary>Writes the HTML next to the PNG and screenshots it.</summary>
    public static void Render(string html, string png)
    {
        string htmlPath = Path.ChangeExtension(png, ".html");
        File.WriteAllText(htmlPath, html);
        var psi = new ProcessStartInfo("/Applications/Google Chrome.app/Contents/MacOS/Google Chrome")
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        psi.ArgumentList.Add("--user-data-dir=" + Path.Combine(Path.GetTempPath(), "trailer-cards-chrome"));
        foreach (var a in ChromeArgs(htmlPath, png)) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("could not start Chrome");
        p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0 || !File.Exists(png)) throw new InvalidOperationException($"Chrome could not render {png}");
    }

    private static string FileUrl(string path) => "file://" + path;

    private static string Escape(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private static string Page(string fontPath, string body, bool transparent) =>
        "<!doctype html><html><head><meta charset=\"utf-8\"><style>\n" +
        $"@font-face {{ font-family: 'Han'; src: url('{FileUrl(fontPath)}'); }}\n" +
        $"html, body {{ margin: 0; width: 1920px; height: 1080px; overflow: hidden; background: {(transparent ? "transparent" : "#0b0a09")}; }}\n" +
        Css + "</style></head><body>" + body + "</body></html>";

    private const string Css = """
        body { font-family: 'Han', sans-serif; color: #fff; position: relative; }
        .main, .sub { text-shadow: 0 3px 14px rgba(0,0,0,.85), 0 0 2px rgba(0,0,0,.9); }
        .story { position: absolute; left: 0; right: 0; bottom: 120px; text-align: center; }
        .story .sub { font-size: 30px; letter-spacing: 12px; color: #e9c46a; margin-bottom: 14px; }
        .story .main { font-size: 66px; letter-spacing: 10px; }
        .story::before { content: ''; position: absolute; left: 18%; right: 18%; top: -40px; bottom: -40px; z-index: -1;
          background: radial-gradient(ellipse at center, rgba(0,0,0,.55) 0%, rgba(0,0,0,0) 70%); }
        .feature { position: absolute; left: 110px; bottom: 150px; padding-left: 34px; border-left: 12px solid #b3261e; }
        .feature .sub { font-size: 32px; color: #e9c46a; letter-spacing: 6px; margin-bottom: 8px; }
        .feature .main { font-size: 80px; letter-spacing: 8px; }
        .name { position: absolute; right: 110px; bottom: 150px; text-align: right; }
        .name .main { font-size: 96px; letter-spacing: 14px; }
        .name .sub { display: inline-block; margin-top: 6px; font-size: 34px; letter-spacing: 10px; color: #fff;
          background: #b3261e; padding: 6px 18px; text-shadow: none; }
        .info { position: absolute; left: 0; right: 0; top: 520px; text-align: center; }
        .info .main { font-size: 64px; letter-spacing: 8px; }
        .info .sub { font-size: 34px; letter-spacing: 6px; color: #e9c46a; margin-top: 12px; }
        .url { position: absolute; left: 0; right: 0; top: 735px; text-align: center; }
        .url .main { font-size: 110px; letter-spacing: 6px; color: #ffd36b; font-family: 'Han', sans-serif; }
        .url .sub { font-size: 36px; letter-spacing: 8px; margin-top: 6px; }
        .big { position: absolute; left: 0; right: 0; top: 0; bottom: 0; display: flex; flex-direction: column;
          align-items: center; justify-content: center; }
        .big .main { font-size: 150px; letter-spacing: 24px; }
        .big .sub { font-size: 44px; letter-spacing: 12px; color: #e9c46a; }
        .logo { position: absolute; left: 0; right: 0; top: 60px; text-align: center; }
        .logo img { width: 640px; filter: drop-shadow(0 8px 24px rgba(0,0,0,.8)); }
        .logo .main { font-size: 40px; letter-spacing: 14px; margin-top: 4px; }
        .say { position: absolute; left: 0; right: 0; bottom: 88px; text-align: center; }
        .say .main { display: inline-block; font-size: 58px; letter-spacing: 6px; padding: 12px 42px; background: rgba(0,0,0,.58); }
        .say .sub { font-size: 30px; color: #e9c46a; letter-spacing: 8px; margin-top: 10px; }
        .cmd1, .cmd2 { position: absolute; top: 330px; }
        .cmd1 { left: 64px; text-align: left; }
        .cmd2 { right: 64px; text-align: right; }
        .cmd1 .main, .cmd2 .main { display: inline-block; font-size: 54px; letter-spacing: 2px; padding: 2px 18px;
          background: rgba(179,38,30,.88); text-shadow: none; }
        .cmd1 .sub, .cmd2 .sub { font-size: 34px; color: #ffd36b; letter-spacing: 4px; margin-top: 6px; }
        .label { position: absolute; left: 54px; top: 46px; font-size: 26px; letter-spacing: 4px; padding: 6px 16px; }
        .label.live { background: #b3261e; color: #fff; }
        .label.ai { border: 2px solid #e9c46a; color: #e9c46a; background: rgba(0,0,0,.45); }
        .cover { position: absolute; inset: 0; background-size: cover; background-position: center; }
        .cover .shade { position: absolute; inset: 0;
          background: linear-gradient(0deg, rgba(5,4,3,.94) 0%, rgba(5,4,3,.7) 22%, rgba(5,4,3,0) 42%),
                      radial-gradient(ellipse at 22% 16%, rgba(5,4,3,.75) 0%, rgba(5,4,3,0) 38%); }
        .cover .clogo { position: absolute; left: 280px; top: 60px; width: 600px; filter: drop-shadow(0 6px 20px rgba(0,0,0,.9)); }
        .cover .ctext { position: absolute; left: 280px; right: 240px; bottom: 64px; }
        .cover .chead { font-size: 84px; letter-spacing: 8px; white-space: nowrap; padding-left: 26px; border-left: 14px solid #b3261e;
          text-shadow: 0 4px 16px rgba(0,0,0,.9); }
        .cover .crow { margin-top: 18px; display: flex; align-items: baseline; gap: 34px; white-space: nowrap; }
        .cover .curl { font-size: 80px; color: #ffd36b; letter-spacing: 2px; text-shadow: 0 4px 16px rgba(0,0,0,.9); }
        .cover .cnote { font-size: 40px; color: #f1e3c6; letter-spacing: 6px; text-shadow: 0 3px 12px rgba(0,0,0,.9); }
        .title { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center;
          background: radial-gradient(ellipse at 50% 45%, #3a2416 0%, #140d09 55%, #050404 100%); }
        .title img { width: 1250px; filter: drop-shadow(0 10px 40px rgba(0,0,0,.9)); }
        .title .sub { font-size: 50px; letter-spacing: 22px; color: #f1e3c6; margin-top: 10px; }
        .title .tag { font-size: 30px; letter-spacing: 10px; color: #c9a45c; margin-top: 22px; }
        """;
}
