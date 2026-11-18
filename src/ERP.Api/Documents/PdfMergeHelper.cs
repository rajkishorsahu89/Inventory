using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using PdfSharpCore.Drawing;

namespace ERP.Api.Documents;

public static class PdfMergeHelper
{
    /// <summary>
    /// Draws the signature strip onto the existing last page, positioned above the
    /// page-number footer so the reading order is: content → signature → footer.
    /// No page extension: the strip is painted into the blank space that most uploaded
    /// PDFs leave before their footer.  Falls back to Append() on encrypted/malformed PDFs.
    /// </summary>
    public static byte[] OverlayOnLastPage(byte[] basePdf, byte[] sigStripPdf)
    {
        var tempSig = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pdf");
        try
        {
            File.WriteAllBytes(tempSig, sigStripPdf);

            using var baseDoc = PdfReader.Open(new MemoryStream(basePdf), PdfDocumentOpenMode.Modify);
            var lastPage = baseDoc.Pages[^1];
            double pageW  = lastPage.Width.Point;
            double pageH  = lastPage.Height.Point;
            double stripH = ContractSignaturePageDocument.StripHeight;

            // XGraphics is Y-down (y=0 = top of page).
            // Reserve ~32 pt for the existing page-number footer at the very bottom,
            // then place the strip immediately above it.
            const double footerReserve = 32;
            double drawY = pageH - stripH - footerReserve;
            if (drawY < 0) drawY = 0; // safety for very short pages

            using var gfx = XGraphics.FromPdfPage(lastPage, XGraphicsPdfPageOptions.Append);
            var sigForm = XPdfForm.FromFile(tempSig);
            gfx.DrawImage(sigForm, 0, drawY, pageW, stripH);
            sigForm.Dispose();

            using var ms = new MemoryStream();
            baseDoc.Save(ms);
            return ms.ToArray();
        }
        catch
        {
            return Append(basePdf, sigStripPdf);
        }
        finally
        {
            if (File.Exists(tempSig)) File.Delete(tempSig);
        }
    }

    /// <summary>
    /// Appends all pages of appendPdf after all pages of basePdf.
    /// </summary>
    public static byte[] Append(byte[] basePdf, byte[] appendPdf)
    {
        try
        {
            using var baseDoc   = PdfReader.Open(new MemoryStream(basePdf),   PdfDocumentOpenMode.Import);
            using var appendDoc = PdfReader.Open(new MemoryStream(appendPdf), PdfDocumentOpenMode.Import);

            using var output = new PdfDocument();
            foreach (var page in baseDoc.Pages)   output.AddPage(page);
            foreach (var page in appendDoc.Pages) output.AddPage(page);

            using var ms = new MemoryStream();
            output.Save(ms);
            return ms.ToArray();
        }
        catch
        {
            return basePdf;
        }
    }
}
