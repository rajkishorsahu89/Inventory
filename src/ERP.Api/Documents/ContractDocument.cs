using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ERP.Api.Documents;

public class ContractDocument : IDocument
{
    private readonly ContractPdfModel _m;

    private const string Primary      = "#6366f1";
    private const string PrimaryDark  = "#4f46e5";
    private const string PrimaryLight = "#eef2ff";
    private const string Muted        = "#6b7280";
    private const string Border       = "#e5e7eb";
    private const string Surface      = "#f9fafb";
    private const string Dark         = "#111827";
    private const string Green        = "#16a34a";
    private const string Amber        = "#d97706";

    public ContractDocument(ContractPdfModel model) => _m = model;
    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.MarginHorizontal(0);
            page.MarginTop(0);
            page.MarginBottom(28);
            page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

            // ── HEADER ────────────────────────────────────────────────────────
            page.Header().Column(col =>
            {
                col.Item().Background(Primary).PaddingHorizontal(40).PaddingVertical(24).Row(row =>
                {
                    // Left: org name + contact details
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_m.OrganisationName).FontSize(22).Bold().FontColor("#ffffff");
                        c.Item().PaddingTop(2).Text("Contract Agreement").FontSize(8.5f).FontColor("#c7d2fe");
                        c.Item().PaddingTop(8).Column(contact =>
                        {
                            if (!string.IsNullOrWhiteSpace(_m.OrganisationAddress))
                                contact.Item().Text(_m.OrganisationAddress).FontSize(8).FontColor("#e0e7ff");
                            if (!string.IsNullOrWhiteSpace(_m.OrganisationPhone) || !string.IsNullOrWhiteSpace(_m.OrganisationEmail))
                            {
                                var line = string.Join("  |  ", new[] { _m.OrganisationPhone, _m.OrganisationEmail }
                                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                                contact.Item().Text(line).FontSize(8).FontColor("#e0e7ff");
                            }
                            if (!string.IsNullOrWhiteSpace(_m.OrganisationPan))
                                contact.Item().Text($"PAN: {_m.OrganisationPan}").FontSize(7.5f).FontColor("#c7d2fe");
                        });
                    });

                    // Right: number + status
                    row.AutoItem().AlignMiddle().Column(c =>
                    {
                        c.Item().AlignRight().Text(_m.ContractNumber).FontSize(15).Bold().FontColor("#ffffff");
                        c.Item().AlignRight().PaddingTop(4).Element(StatusPill);
                        c.Item().AlignRight().PaddingTop(3)
                            .Text(_m.PartyType == "Employee" ? "Employment Contract" : _m.ContractType)
                            .FontSize(8.5f).FontColor("#c7d2fe");
                    });
                });

                // Bottom accent stripe
                col.Item().Height(3).Background(PrimaryDark);
            });

            // ── CONTENT ───────────────────────────────────────────────────────
            page.Content().PaddingHorizontal(40).PaddingTop(24).Column(col =>
            {
                col.Spacing(20);

                // Info bar: party / period / value
                col.Item().Background(PrimaryLight).Padding(16).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(_m.PartyType).FontSize(7.5f).Bold().FontColor(Primary);
                        c.Item().PaddingTop(3).Text(_m.PartyName).FontSize(12).Bold().FontColor(Dark);
                        if (_m.PartyType == "Employee")
                        {
                            if (!string.IsNullOrWhiteSpace(_m.PartyEmployeeCode))
                                c.Item().PaddingTop(2).Text($"ID: {_m.PartyEmployeeCode}").FontSize(8.5f).FontColor(Muted);
                            if (!string.IsNullOrWhiteSpace(_m.PartyEmail))
                                c.Item().PaddingTop(1).Text(_m.PartyEmail).FontSize(8.5f).FontColor(Muted);
                        }
                    });

                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text("Period").FontSize(7.5f).Bold().FontColor(Primary);
                        c.Item().PaddingTop(3).Text(_m.StartDate.ToString("dd MMM yyyy")).FontSize(11).Bold().FontColor(Dark);
                        c.Item().Text(_m.EndDate.HasValue ? $"to {_m.EndDate.Value:dd MMM yyyy}" : "Open-ended")
                            .FontSize(9).FontColor(Muted);
                    });

                    if (_m.Value > 0)
                    {
                        row.AutoItem().AlignMiddle().Column(c =>
                        {
                            c.Item().AlignRight().Text("Contract Value").FontSize(7.5f).Bold().FontColor(Primary);
                            c.Item().AlignRight().PaddingTop(3).Text($"₹{_m.Value:N2}").FontSize(13).Bold().FontColor(Dark);
                        });
                    }
                });

                // Subject — hide if empty
                if (!string.IsNullOrWhiteSpace(_m.Title))
                {
                    col.Item().Column(c =>
                    {
                        c.Item().Text("Subject").FontSize(7.5f).Bold().FontColor(Muted);
                        c.Item().PaddingTop(5).BorderLeft(3).BorderColor(Primary).PaddingLeft(10)
                            .Text(_m.Title).FontSize(12).SemiBold().FontColor(Dark);
                    });
                }

                // Notes (may contain HTML from rich-text editor)
                if (!string.IsNullOrWhiteSpace(_m.Notes))
                {
                    col.Item().Column(c =>
                    {
                        c.Item().Text("Terms & Conditions").FontSize(7.5f).Bold().FontColor(Muted);
                        c.Item().PaddingTop(5).Background(Surface).BorderLeft(2).BorderColor(Border)
                            .PaddingLeft(10).PaddingVertical(8).PaddingRight(8)
                            .Column(inner => HtmlPdfRenderer.Render(inner, _m.Notes, Surface, Border));
                    });
                }

                // Line items
                if (_m.Lines.Count > 0)
                {
                    col.Item().Column(c =>
                    {
                        c.Item().Text("Line Items").FontSize(7.5f).Bold().FontColor(Muted);
                        c.Item().PaddingTop(5).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(5);
                                cols.RelativeColumn(1);
                                cols.RelativeColumn(2);
                                cols.RelativeColumn(2);
                            });

                            table.Header(h =>
                            {
                                h.Cell().Background(Primary).PaddingHorizontal(10).PaddingVertical(7)
                                    .Text("Description").FontSize(9).SemiBold().FontColor("#ffffff");
                                h.Cell().Background(Primary).PaddingHorizontal(10).PaddingVertical(7)
                                    .AlignRight().Text("Qty").FontSize(9).SemiBold().FontColor("#ffffff");
                                h.Cell().Background(Primary).PaddingHorizontal(10).PaddingVertical(7)
                                    .AlignRight().Text("Unit Price").FontSize(9).SemiBold().FontColor("#ffffff");
                                h.Cell().Background(Primary).PaddingHorizontal(10).PaddingVertical(7)
                                    .AlignRight().Text("Amount").FontSize(9).SemiBold().FontColor("#ffffff");
                            });

                            bool alt = false;
                            foreach (var line in _m.Lines)
                            {
                                var bg = alt ? Surface : "#ffffff";
                                table.Cell().Background(bg).PaddingHorizontal(10).PaddingVertical(6)
                                    .Text(line.Description).FontSize(9.5f).FontColor(Dark);
                                table.Cell().Background(bg).PaddingHorizontal(10).PaddingVertical(6)
                                    .AlignRight().Text(line.Qty.ToString("0.##")).FontSize(9.5f).FontColor(Dark);
                                table.Cell().Background(bg).PaddingHorizontal(10).PaddingVertical(6)
                                    .AlignRight().Text($"₹{line.UnitPrice:N2}").FontSize(9.5f).FontColor(Dark);
                                table.Cell().Background(bg).PaddingHorizontal(10).PaddingVertical(6)
                                    .AlignRight().Text($"₹{line.Amount:N2}").FontSize(9.5f).FontColor(Dark);
                                alt = !alt;
                            }

                            // Total row
                            table.Cell().ColumnSpan(3).Background(PrimaryLight)
                                .PaddingHorizontal(10).PaddingVertical(8).AlignRight()
                                .Text("Total Contract Value").FontSize(9.5f).SemiBold().FontColor(Primary);
                            table.Cell().Background(PrimaryLight)
                                .PaddingHorizontal(10).PaddingVertical(8).AlignRight()
                                .Text($"₹{_m.Value:N2}").FontSize(9.5f).Bold().FontColor(Primary);
                        });
                    });
                }
                else if (_m.Value > 0)
                {
                    col.Item().AlignRight().Background(PrimaryLight).Padding(12).Row(r =>
                    {
                        r.AutoItem().Text("Total Contract Value").FontSize(10).SemiBold().FontColor(Primary);
                        r.ConstantItem(20);
                        r.AutoItem().Text($"₹{_m.Value:N2}").FontSize(11).Bold().FontColor(Primary);
                    });
                }

                // ── Signature block — anchored to bottom of the last page ────
                // Extend() fills all remaining column space; AlignBottom() places
                // the signature row at the bottom of that space instead of after it.
                col.Item().Extend().AlignBottom().PaddingTop(8).Row(sigRow =>
                {
                    sigRow.RelativeItem()
                        .Background(Surface).Border(1).BorderColor(Border).Padding(14)
                        .Column(c => RenderSig(c,
                            "Authorised by Organisation", _m.OrganisationName,
                            _m.SignatureType, _m.SignatureName, _m.SignatureData, _m.SignedAt));

                    sigRow.ConstantItem(16);

                    sigRow.RelativeItem()
                        .Background(Surface).Border(1).BorderColor(Border).Padding(14)
                        .Column(c => RenderSig(c,
                            "Authorised by Party", _m.PartyName,
                            _m.PartySignatureType, _m.PartySignatureName, _m.PartySignatureData, _m.PartySignedAt));
                });
            });

            // ── FOOTER ────────────────────────────────────────────────────────
            page.Footer().Background(PrimaryLight).PaddingHorizontal(40).PaddingVertical(9).Row(row =>
            {
                row.RelativeItem()
                    .Text($"Contract {_m.ContractNumber}  ·  {_m.OrganisationName}  ·  Confidential")
                    .FontSize(7.5f).FontColor(Primary);
                row.AutoItem().Text(t =>
                {
                    t.Span("Page ").FontSize(7.5f).FontColor(Muted);
                    t.CurrentPageNumber().FontSize(7.5f).Bold().FontColor(Primary);
                    t.Span(" / ").FontSize(7.5f).FontColor(Muted);
                    t.TotalPages().FontSize(7.5f).Bold().FontColor(Primary);
                });
            });
        });
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private void StatusPill(IContainer c)
    {
        var (bg, fg) = _m.Status switch
        {
            "Active"           => ("#dcfce7", "#15803d"),
            "Draft"            => ("#e0e7ff", "#4338ca"),
            "PendingApproval"  => ("#fef9c3", "#a16207"),
            "PendingSignature" => ("#ede9fe", "#7c3aed"),
            "Terminated"       => ("#fee2e2", "#b91c1c"),
            _                  => ("#f3f4f6", "#374151"),
        };

        var label = _m.Status switch
        {
            "PendingApproval"  => "Pending Approval",
            "PendingSignature" => "Pending Signature",
            _ => _m.Status,
        };

        c.Background(bg).PaddingHorizontal(6).PaddingVertical(2)
            .Text(label).FontSize(8).Bold().FontColor(fg);
    }

    private static void RenderSig(ColumnDescriptor col,
        string heading, string signerName,
        string? sigType, string? sigName, string? sigData, DateTime? signedAt)
    {
        col.Item().Text(heading).FontSize(7.5f).SemiBold().FontColor(Primary);

        // Fixed-height signature area — both columns stay the same height regardless of content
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
                    catch { /* skip corrupt data */ }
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
                // else: empty — the bottom border serves as the blank signing line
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
