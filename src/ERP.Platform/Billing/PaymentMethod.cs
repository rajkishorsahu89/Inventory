namespace ERP.Platform.Billing;

public class PaymentMethod
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string? RazorpayCustomerId { get; private set; }
    public string? Last4 { get; private set; }
    public string? Brand { get; private set; }   // Visa / Mastercard / UPI / etc.
    public string? Network { get; private set; } // card / upi / netbanking
    public bool IsDefault { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PaymentMethod() { }

    public static PaymentMethod Create(Guid organisationId, string? razorpayCustomerId,
        string? last4, string? brand, string? network)
        => new()
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            RazorpayCustomerId = razorpayCustomerId,
            Last4 = last4,
            Brand = brand,
            Network = network,
            IsDefault = true,
            CreatedAt = DateTime.UtcNow,
        };

    public void Update(string? last4, string? brand, string? network)
    {
        Last4 = last4;
        Brand = brand;
        Network = network;
    }
}
