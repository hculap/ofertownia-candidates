using System.Diagnostics.CodeAnalysis;
using Ofertownia.Candidates.Contracts;

namespace Ofertownia.Candidates.Consents;

public static class ConsentValidator
{
    public const string GrantedRequiredMessage = "Wartość zgody jest wymagana.";

    public static bool TryValidate(
        ConsentRequest request,
        [NotNullWhen(true)] out ConsentChange? change,
        out ValidationErrors errors)
    {
        errors = new ValidationErrors();

        if (string.IsNullOrEmpty(request.Type))
        {
            errors.Add("type", "Rodzaj zgody jest wymagany.");
        }
        else if (!ConsentTypes.IsKnown(request.Type))
        {
            errors.Add("type", ConsentTypes.UnknownMessage);
        }

        if (request.Granted is null)
        {
            errors.Add("granted", GrantedRequiredMessage);
        }

        change = errors.IsEmpty ? new ConsentChange(request.Type!, request.Granted!.Value) : null;
        return change is not null;
    }
}
