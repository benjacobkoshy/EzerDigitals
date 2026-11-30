#:package Markdig@0.40.0
#:property PublishAot=false
#:property ManagePackageVersionsCentrally=false

// Converts the Markdown documents in docs/owner and docs/developer into print-ready HTML and PDF
// files in artifacts/docs. PDFs are printed with Microsoft Edge in headless mode.
// Usage (from the repository root): dotnet run docs/tools/build-pdfs.cs

using System.Diagnostics;
using System.Net;
using System.Text;
using Markdig;

var root = FindRepositoryRoot();
var outputRoot = Path.Combine(root, "artifacts", "docs");
var pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();
var edge = FindEdge();
var version = System.Text.RegularExpressions.Regex.Match(
    File.ReadAllText(Path.Combine(root, "Directory.Build.props")), "<Version>([^<]+)</Version>").Groups[1].Value;
var failures = 0;

foreach (var (folder, label) in new[] { ("owner", "Shop documents"), ("developer", "Developer documents") })
{
    var source = Path.Combine(root, "docs", folder);
    var target = Path.Combine(outputRoot, folder);
    Directory.CreateDirectory(target);

    foreach (var markdownPath in Directory.GetFiles(source, "*.md").Order(StringComparer.Ordinal))
    {
        var name = Path.GetFileNameWithoutExtension(markdownPath);
        var markdown = File.ReadAllText(markdownPath, Encoding.UTF8);
        var title = markdown.Split('\n').FirstOrDefault(l => l.StartsWith("# ", StringComparison.Ordinal))?[2..].Trim() ?? name;
        var html = Page(title, label, version, Markdown.ToHtml(markdown, pipeline));

        var htmlPath = Path.Combine(target, name + ".html");
        File.WriteAllText(htmlPath, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        if (edge is null)
        {
            Console.WriteLine($"  HTML  {Path.GetRelativePath(root, htmlPath)}");
            continue;
        }

        var pdfPath = Path.Combine(target, name + ".pdf");
        if (PrintToPdf(edge, htmlPath, pdfPath))
        {
            Console.WriteLine($"  PDF   {Path.GetRelativePath(root, pdfPath)}");
        }
        else
        {
            failures++;
            Console.Error.WriteLine($"  FAILED to print {name}.pdf");
        }
    }
}

if (edge is null)
{
    Console.WriteLine("Microsoft Edge was not found, so only HTML was produced. Open the HTML files and print them to PDF.");
}

return failures == 0 ? 0 : 1;

static bool PrintToPdf(string edge, string htmlPath, string pdfPath)
{
    if (File.Exists(pdfPath))
    {
        File.Delete(pdfPath);
    }

    var profile = Path.Combine(Path.GetTempPath(), "ezer-docs-edge-" + Guid.NewGuid().ToString("N"));
    var start = new ProcessStartInfo(edge)
    {
        UseShellExecute = false,
        RedirectStandardError = true,
        RedirectStandardOutput = true,
    };
    foreach (var argument in new[]
    {
        "--headless", "--disable-gpu", "--no-first-run", "--no-pdf-header-footer",
        "--user-data-dir=" + profile,
        "--print-to-pdf=" + pdfPath,
        new Uri(htmlPath).AbsoluteUri,
    })
    {
        start.ArgumentList.Add(argument);
    }

    using var process = Process.Start(start)!;
    process.StandardOutput.ReadToEnd();
    process.StandardError.ReadToEnd();
    process.WaitForExit(120_000);

    try { Directory.Delete(profile, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    return File.Exists(pdfPath) && new FileInfo(pdfPath).Length > 0;
}

static string? FindEdge() => new[]
{
    Environment.ExpandEnvironmentVariables(@"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe"),
    Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\Microsoft\Edge\Application\msedge.exe"),
}.FirstOrDefault(File.Exists);

static string FindRepositoryRoot()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EzerDigitals.sln")))
    {
        directory = directory.Parent;
    }

    return directory?.FullName ?? throw new InvalidOperationException("Run this from inside the Ezer Digitals repository.");
}

static string Page(string title, string label, string version, string body) => $$"""
<!doctype html>
<html lang="en-IN">
<head>
<meta charset="utf-8">
<title>{{WebUtility.HtmlEncode(title)}}</title>
<style>
  @page { size: A4; margin: 18mm 16mm 18mm 16mm; }
  :root { --ink:#1f2937; --muted:#6b7280; --accent:#1d4ed8; --line:#d1d5db; --soft:#f3f4f6; }
  html { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
  body { font-family: "Segoe UI", Arial, sans-serif; font-size: 10.5pt; line-height: 1.5; color: var(--ink); margin: 0; }
  .brand { display:flex; justify-content:space-between; border-bottom: 2px solid var(--accent); padding-bottom: 6px; margin-bottom: 18px;
           font-size: 9pt; color: var(--muted); }
  .brand b { color: var(--accent); font-size: 11pt; letter-spacing: .3px; }
  h1 { font-size: 20pt; color: var(--accent); margin: 0 0 12px; line-height: 1.2; }
  h2 { font-size: 14pt; margin: 22px 0 8px; padding-bottom: 3px; border-bottom: 1px solid var(--line); break-after: avoid; }
  h3 { font-size: 11.5pt; margin: 16px 0 6px; break-after: avoid; }
  p, ul, ol { margin: 6px 0; }
  li { margin: 2px 0; }
  table { border-collapse: collapse; width: 100%; margin: 8px 0 12px; font-size: 9.5pt; break-inside: auto; }
  tr { break-inside: avoid; }
  th, td { border: 1px solid var(--line); padding: 5px 7px; text-align: left; vertical-align: top; }
  th { background: var(--soft); font-weight: 600; }
  code { font-family: Consolas, "Cascadia Mono", monospace; font-size: 9pt; background: var(--soft); padding: 0 3px; border-radius: 3px; }
  pre { background: var(--soft); border: 1px solid var(--line); border-radius: 4px; padding: 8px 10px; font-size: 8.5pt;
        line-height: 1.35; white-space: pre-wrap; break-inside: avoid; }
  pre code { background: none; padding: 0; }
  blockquote { margin: 10px 0; padding: 8px 12px; border-left: 4px solid var(--accent); background: #eff6ff; break-inside: avoid; }
  blockquote p { margin: 2px 0; }
  hr { border: 0; border-top: 1px solid var(--line); margin: 18px 0; }
  a { color: var(--accent); text-decoration: none; }
  input[type=checkbox] { margin-right: 6px; }
  ul.contains-task-list { list-style: none; padding-left: 4px; }
</style>
</head>
<body>
<div class="brand"><b>EZER DIGITALS</b><span>{{WebUtility.HtmlEncode(label)}} · Version {{WebUtility.HtmlEncode(version)}}</span></div>
{{body}}
</body>
</html>
""";
