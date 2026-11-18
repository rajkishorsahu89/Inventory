using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

/// <summary>
/// Single-page PDF containing only the signature blocks.
/// Appended to an uploaded contract PDF so electronic signatures are always visible.
/// </summary>
public class ContractSignaturePageDocument(ContractPdfModel m) : IDocument
{
    private const string Primary     = "#6366f1";
    private const string PrimaryLight = "#eef2ff";
    private const string Muted       = "#6b7280";
    private const string Border      = "#e5e7eb";
    private const string Surface     = "#f9fafb";
    private const string Dark        = "#111827";
    private const string Green       = "#16a34a";
    private const string Amber       = "#d97706";

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    // Strip height in PDF points — must match PdfMergeHelper.StripHeight
    public const float StripHeight = 240f;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            // Compact strip: A4 width × StripHeight so it overlays cleanly on the last page
            page.Size(new PageSize(595, StripHeight));
            page.MarginHorizontal(40);
            page.MarginTop(14);
            page.MarginBottom(10);
            page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

            page.Content().Column(col =>
            {
                col.Spacing(8);

                // Header strip
                col.Item().Background(PrimaryLight).Padding(14).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Electronic Signature Certificate").FontSize(13).Bold().FontColor(Primary);
                        c.Item().PaddingTop(2).Text($"Contract {m.ContractNumber} · {m.Title}").FontSize(9).FontColor(Muted);
                    });
                    row.AutoItem().AlignMiddle()
                        .Text(m.StartDate.ToString("dd MMM yyyy")).FontSize(9).FontColor(Muted);
                });

                // Signatures row
                col.Item().Row(sigRow =>
                {
                    sigRow.RelativeItem()
                        .Background(Surface).Border(1).BorderColor(Border).Padding(14)
                        .Column(c => RenderSig(c,
                            "Authorised by Organisation", m.OrganisationName,
                            m.SignatureType, m.SignatureName, m.SignatureData, m.SignedAt));

                    sigRow.ConstantItem(16);

                    sigRow.RelativeItem()
                        .Background(Surface).Border(1).BorderColor(Border).Padding(14)
                        .Column(c => RenderSig(c,
                            "Authorised by Party", m.PartyName,
                            m.PartySignatureType, m.PartySignatureName, m.PartySignatureData, m.PartySignedAt));
                });

                // Footer note
                col.Item().PaddingTop(8)
                    .Text("This page is a system-generated electronic signature record appended to the original contract document.")
                    .FontSize(7.5f).FontColor(Muted).Italic();
            });
        });
    }

    private static void RenderSig(ColumnDescriptor col,
        string heading, string signerName,
        string? sigType, string? sigName, string? sigData, DateTime? signedAt)
    {
        col.Item().Text(heading).FontSize(7.5f).SemiBold().FontColor(Primary);

        col.Item().PaddingTop(8).Height(64).BorderBottom(1).BorderColor(Primary)
            .Element(box =>
            {
                if (sigType == "image" && !string.IsNullOrEmpty(sigData))
                {
                    try
                    {
                        var comma = sigData.IndexOf(',');
                        var raw = comma >= 0 ? sigData[(comma + 1)..].Trim() : sigData;
                        box.AlignMiddle().AlignLeft()
                           .MaxHeight(56).MaxWidth(160).Image(Convert.FromBase64String(raw)).FitArea();
                    }
                    catch { }
                }
                else if (sigType == "text" && !string.IsNullOrEmpty(sigName))
                {
                    box.AlignBottom().PaddingBottom(4)
                       .Text(sigName).FontSize(18).Italic().FontColor(Primary);
                }
                else if (sigType == "document")
                {
                    box.AlignBottom().PaddingBottom(6)
                       .Text("✓ Document signed").FontSize(9).FontColor(Green);
                }
            });

        col.Item().PaddingTop(6).Column(inner =>
        {
            inner.Item().Text(signerName).FontSize(9).SemiBold().FontColor(Dark);
            inner.Item().PaddingTop(1).Text("Authorised Signatory").FontSize(8).FontColor(Muted);
            if (signedAt.HasValue)
                inner.Item().PaddingTop(3)
                    .Text($"Signed {signedAt.Value:dd MMM yyyy}").FontSize(7.5f).FontColor(Green);
            else
                inner.Item().PaddingTop(3)
                    .Text("Pending signature").FontSize(7.5f).FontColor(Amber);
        });
    }
}
