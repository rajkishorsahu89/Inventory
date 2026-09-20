using ERP.BuildingBlocks.Domain;
using ERP.Platform.Email;

namespace ERP.Platform.Tests;

public class CommunicationTests
{
    [Fact]
    public void Sent_WithValidData_SetsFields()
    {
        var tenantId = Guid.NewGuid();

        var communication = Communication.Sent(tenantId, "user@example.com", "Subject", "Body", "user.invited", null);

        Assert.Equal(tenantId, communication.TenantId);
        Assert.Equal(CommunicationStatus.Sent, communication.Status);
        Assert.Null(communication.ErrorMessage);
        Assert.Equal(0, communication.RetryCount);
    }

    [Fact]
    public void Failed_WithValidData_RecordsError()
    {
        var communication = Communication.Failed(null, "user@example.com", "Subject", "Body", null, null, "Connection timed out.");

        Assert.Null(communication.TenantId);
        Assert.Equal(CommunicationStatus.Failed, communication.Status);
        Assert.Equal("Connection timed out.", communication.ErrorMessage);
    }

    [Fact]
    public void RecordResendAttempt_Succeeding_ClearsErrorAndIncrementsRetryCount()
    {
        var communication = Communication.Failed(Guid.NewGuid(), "user@example.com", "Subject", "Body", null, null, "Timed out.");

        communication.RecordResendAttempt(succeeded: true, errorMessage: null);

        Assert.Equal(CommunicationStatus.Sent, communication.Status);
        Assert.Null(communication.ErrorMessage);
        Assert.Equal(1, communication.RetryCount);
    }

    [Fact]
    public void RecordResendAttempt_FailingAgain_KeepsFailedAndRecordsNewError()
    {
        var communication = Communication.Failed(Guid.NewGuid(), "user@example.com", "Subject", "Body", null, null, "Timed out.");

        communication.RecordResendAttempt(succeeded: false, errorMessage: "Still timed out.");

        Assert.Equal(CommunicationStatus.Failed, communication.Status);
        Assert.Equal("Still timed out.", communication.ErrorMessage);
        Assert.Equal(1, communication.RetryCount);
    }
}

public class EmailAccountTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var tenantId = Guid.NewGuid();

        var account = EmailAccount.Create(tenantId, "Primary", "Acme HR", true, "GMail", "acme.com", false, true);

        Assert.Equal(tenantId, account.TenantId);
        Assert.Equal("Primary", account.Name);
        Assert.Equal("Acme HR", account.FromDisplayName);
        Assert.True(account.IsDefaultOutgoing);
        Assert.Equal("GMail", account.Service);
        Assert.Equal("acme.com", account.Domain);
        Assert.False(account.EnableIncoming);
        Assert.True(account.EnableOutgoing);
    }

    [Fact]
    public void Create_WithBlankName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => EmailAccount.Create(Guid.NewGuid(), " ", "Acme HR", false, null, null, false, true));

    [Fact]
    public void Create_WithBlankFromDisplayName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => EmailAccount.Create(Guid.NewGuid(), "Primary", " ", false, null, null, false, true));

    [Fact]
    public void SetAsDefault_ThenClearDefault_TogglesFlag()
    {
        var account = EmailAccount.Create(Guid.NewGuid(), "Primary", "Acme HR", false, null, null, false, true);

        account.SetAsDefault();
        Assert.True(account.IsDefaultOutgoing);

        account.ClearDefault();
        Assert.False(account.IsDefaultOutgoing);
    }
}

public class EmailTemplateTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var tenantId = Guid.NewGuid();

        var template = EmailTemplate.Create(tenantId, EmailTemplateCatalog.UserInvited, "Welcome!", "<p>Hi</p>");

        Assert.Equal(tenantId, template.TenantId);
        Assert.Equal(EmailTemplateCatalog.UserInvited, template.Code);
        Assert.Equal("Welcome!", template.Subject);
    }

    [Fact]
    public void Create_WithBlankSubject_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => EmailTemplate.Create(Guid.NewGuid(), EmailTemplateCatalog.UserInvited, " ", "Body"));

    [Fact]
    public void Create_WithBlankBody_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => EmailTemplate.Create(Guid.NewGuid(), EmailTemplateCatalog.UserInvited, "Subject", " "));

    [Fact]
    public void UpdateContent_WithValidData_UpdatesFieldsAndTimestamp()
    {
        var template = EmailTemplate.Create(Guid.NewGuid(), EmailTemplateCatalog.UserInvited, "Old subject", "Old body");
        var originalUpdatedAt = template.UpdatedAt;

        template.UpdateContent("New subject", "New body");

        Assert.Equal("New subject", template.Subject);
        Assert.Equal("New body", template.Body);
        Assert.True(template.UpdatedAt >= originalUpdatedAt);
    }
}

public class EmailTemplateCatalogTests
{
    [Fact]
    public void Get_WithKnownCode_ReturnsDefinition()
    {
        var definition = EmailTemplateCatalog.Get(EmailTemplateCatalog.UserInvited);

        Assert.Equal(EmailTemplateCatalog.UserInvited, definition.Code);
        Assert.Contains("SenderName", definition.Placeholders);
    }

    [Fact]
    public void Get_WithUnknownCode_ThrowsArgumentException()
        => Assert.Throws<ArgumentException>(() => EmailTemplateCatalog.Get("not-a-real-code"));
}

public class SavedEmailTemplateTests
{
    [Fact]
    public void Create_WithValidData_SetsFields()
    {
        var tenantId = Guid.NewGuid();

        var template = SavedEmailTemplate.Create(tenantId, "Interview follow-up", "Following up", "<p>Thanks for your time.</p>");

        Assert.Equal(tenantId, template.TenantId);
        Assert.Equal("Interview follow-up", template.Name);
        Assert.Equal("Following up", template.Subject);
    }

    [Fact]
    public void Create_WithBlankName_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => SavedEmailTemplate.Create(Guid.NewGuid(), " ", "Subject", "Body"));

    [Fact]
    public void Create_WithBlankSubject_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => SavedEmailTemplate.Create(Guid.NewGuid(), "Name", " ", "Body"));

    [Fact]
    public void Create_WithBlankBody_ThrowsDomainException()
        => Assert.Throws<DomainException>(() => SavedEmailTemplate.Create(Guid.NewGuid(), "Name", "Subject", " "));

    [Fact]
    public void Update_WithValidData_UpdatesFieldsAndTimestamp()
    {
        var template = SavedEmailTemplate.Create(Guid.NewGuid(), "Old name", "Old subject", "Old body");
        var originalUpdatedAt = template.UpdatedAt;

        template.Update("New name", "New subject", "New body");

        Assert.Equal("New name", template.Name);
        Assert.Equal("New subject", template.Subject);
        Assert.Equal("New body", template.Body);
        Assert.True(template.UpdatedAt >= originalUpdatedAt);
    }
}
