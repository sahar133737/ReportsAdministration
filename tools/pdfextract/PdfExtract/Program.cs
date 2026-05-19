using System.Text;
using UglyToad.PdfPig;

var pdfPath = args.Length > 0 ? args[0] : @"c:\Users\nsaha\Downloads\Primer2.pdf";
var outPath = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "primer2_extracted.txt");

using var document = PdfDocument.Open(pdfPath);
var sb = new StringBuilder();
foreach (var page in document.GetPages())
{
    sb.AppendLine($"--- PAGE {page.Number} ---");
    sb.AppendLine(page.Text);
    sb.AppendLine();
}

File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
Console.WriteLine(outPath);
