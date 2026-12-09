using CampusCanteen.Api.Infrastructure.Email;
using FluentAssertions;

namespace CampusCanteen.Api.Tests.Infrastructure.Email;

public sealed class EmailHtmlFormatterTests
{
    [Fact]
    public void Given_RomanianSubjectAndBody_When_Formatting_Then_RendersBrandedEmail()
    {
        const string subject = "Actualizare comandă ABC12345 - Cantina Campus";
        const string body = "Comanda ta este gata de ridicare.\n\nComanda: ABC12345";

        var html = EmailHtmlFormatter.Format(subject, body);

        html.Should().Contain("<html lang=\"ro\">");
        html.Should().Contain("CAMPUSCANTEEN");
        html.Should().Contain(subject);
        html.Should().Contain("Comanda ta este gata de ridicare.");
        html.Should().Contain("Comanda: ABC12345");
        html.Should().Contain("background-color:#f1f5f4");
        html.Should().Contain("<tr><td style=\"padding:0 0 8px;vertical-align:top;\">Comanda ta este gata de ridicare.</td></tr>");
        html.Should().Contain("<tr><td height=\"10\"");
        html.Should().NotContain("white-space:pre-line");
    }

    [Fact]
    public void Given_HtmlInSubjectOrBody_When_Formatting_Then_EncodesMarkup()
    {
        var html = EmailHtmlFormatter.Format("<script>subject</script>", "<img src=x onerror=alert(1)>");

        html.Should().Contain("&lt;script&gt;subject&lt;/script&gt;");
        html.Should().Contain("&lt;img src=x onerror=alert(1)&gt;");
        html.Should().NotContain("<script>");
        html.Should().NotContain("<img");
    }
}
