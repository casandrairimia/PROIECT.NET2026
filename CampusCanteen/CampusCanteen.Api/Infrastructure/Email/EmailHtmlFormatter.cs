using System.Net;
using System.Text;

namespace CampusCanteen.Api.Infrastructure.Email;

public static class EmailHtmlFormatter
{
    public static string Format(string subject, string body)
    {
        var safeSubject = WebUtility.HtmlEncode(subject);
        var formattedBody = FormatBody(body);

        return $"""
            <!doctype html>
            <html lang="ro">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
            </head>
            <body style="margin:0;padding:24px 12px;background-color:#f1f5f4;font-family:Arial,Helvetica,sans-serif;color:#172b2b;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="border-collapse:collapse;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="600" cellspacing="0" cellpadding="0" style="width:100%;max-width:600px;border-collapse:separate;border-spacing:0;background-color:#ffffff;border-radius:16px;overflow:hidden;">
                      <tr>
                        <td style="padding:26px 32px;background-color:#126e63;color:#ffffff;">
                          <div style="font-size:12px;font-weight:bold;letter-spacing:2px;">CAMPUSCANTEEN</div>
                          <div style="padding-top:7px;font-size:14px;color:#dcf4ef;">Meniul tău, fără griji.</div>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:32px;">
                          <div style="margin-bottom:10px;font-size:12px;font-weight:bold;letter-spacing:1px;text-transform:uppercase;color:#168477;">Mesaj de la cantină</div>
                          <h1 style="margin:0 0 20px;font-size:24px;line-height:1.3;color:#173c38;">{safeSubject}</h1>
                          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="border-collapse:collapse;font-size:16px;line-height:1.6;color:#344b49;">
                            {formattedBody}
                          </table>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:18px 32px;border-top:1px solid #e6eeec;background-color:#f8faf9;font-size:12px;line-height:1.5;color:#687b78;">
                          Mesaj automat emis de CampusCanteen. Te rugăm să nu răspunzi la acest email.
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string FormatBody(string body)
    {
        var rows = new StringBuilder();
        foreach (var line in body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                rows.AppendLine("""<tr><td height="10" style="height:10px;font-size:1px;line-height:10px;">&nbsp;</td></tr>""");
                continue;
            }

            var safeLine = WebUtility.HtmlEncode(line);
            rows.Append("""<tr><td style="padding:0 0 8px;vertical-align:top;">""")
                .Append(safeLine)
                .AppendLine("</td></tr>");
        }

        return rows.ToString();
    }
}
