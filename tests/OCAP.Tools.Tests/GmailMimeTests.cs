using System.Text;
using FluentAssertions;
using OCAP.Providers.Google.Abstractions.Models;
using OCAP.Providers.Google.Gmail;

namespace OCAP.Tools.Tests;

public class GmailMimeTests
{
    [Fact]
    public void WithoutASender_TheHeadersStayTogether_AndOnlyTheBodyFollowsTheBlankLine()
    {
        var mime = GoogleGmailHttpProvider.BuildMime(new EmailMessage
        {
            To = "ana@example.com",
            Subject = "Hola",
            Body = "Había una vez una pequeña estrella llamada Luli."
        });

        var parts = mime.Split("\r\n\r\n");
        parts.Should().HaveCount(2, "la primera línea vacía separa cabeceras y cuerpo");
        parts[0].Split("\r\n").Should().Equal(
            "To: ana@example.com",
            "Subject: Hola",
            "MIME-Version: 1.0",
            "Content-Type: text/plain; charset=utf-8",
            "Content-Transfer-Encoding: base64");
        Encoding.UTF8.GetString(Convert.FromBase64String(parts[1])).Should().Be("Había una vez una pequeña estrella llamada Luli.");
    }

    [Fact]
    public void ASubjectWithAccents_IsEncoded_AndReadsBackTheSame()
    {
        const string subject = "Érase una vez una estrella brillante que soñaba con ser la más luminosa del cielo";

        var mime = GoogleGmailHttpProvider.BuildMime(new EmailMessage { To = "ana@example.com", Subject = subject, Body = "x" });

        var headers = mime.Split("\r\n\r\n")[0];
        headers.Should().MatchRegex("^[\\x00-\\x7F]*$", "una cabecera solo admite ASCII");
        var lines = headers.Split("\r\n").SkipWhile(l => !l.StartsWith("Subject: ")).TakeWhile((l, i) => i == 0 || l.StartsWith(' ')).ToList();
        lines.Should().OnlyContain(l => l.Length <= 76);
        var decoded = string.Concat(lines.Select(l => l.Replace("Subject: ", "").Trim())
            .Select(w => Encoding.UTF8.GetString(Convert.FromBase64String(w["=?UTF-8?B?".Length..^2]))));
        decoded.Should().Be(subject);
    }

    [Fact]
    public void ALineBreakInTheSubject_CannotAddHeaders()
    {
        var mime = GoogleGmailHttpProvider.BuildMime(new EmailMessage { To = "ana@example.com", Subject = "Hola\r\nBcc: otro@example.com", Body = "x" });

        mime.Split("\r\n\r\n")[0].Split("\r\n").Should().NotContain(l => l.StartsWith("Bcc:"));
    }

    [Fact]
    public void ALongBody_IsWrappedInShortLines()
    {
        var mime = GoogleGmailHttpProvider.BuildMime(new EmailMessage { To = "ana@example.com", Subject = "x", Body = new string('a', 2000) });

        mime.Split("\r\n\r\n")[1].Split("\r\n").Should().OnlyContain(l => l.Length <= 76);
    }
}
