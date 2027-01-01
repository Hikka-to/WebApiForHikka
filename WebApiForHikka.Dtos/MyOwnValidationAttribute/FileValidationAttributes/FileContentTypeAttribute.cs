using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace WebApiForHikka.Dtos.MyOwnValidationAttribute.FileValidationAttributes;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class FileContentTypeAttribute : ValidationAttribute
{
    public FileContentTypeAttribute(string contentType)
    {
        ErrorMessage = "File type must be {0}";

        ContentType = contentType;
    }

    // ReSharper disable once MemberCanBePrivate.Global
    public string ContentType { get; }

    public override bool IsValid(object? value)
    {
        if (value == null)
            return true;

        if (value is not IFormFile file)
            throw new ArgumentException("The property must be an IFormFile", nameof(value));

        var fileContentType = file.ContentType;
        if (string.IsNullOrEmpty(fileContentType))
            return false;

        return ContentType.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Any(type =>
        {
            var fileParts = type.Split('*');
            if (fileParts.Length == 1)
                return string.Equals(fileContentType, type, StringComparison.OrdinalIgnoreCase);

            if (!fileContentType.StartsWith(fileParts.First(), StringComparison.OrdinalIgnoreCase) ||
                !fileContentType.EndsWith(fileParts.Last(), StringComparison.OrdinalIgnoreCase))
                return false;

            var index = 0;
            foreach (var part in fileParts)
            {
                var found = fileContentType.IndexOf(part, index, StringComparison.OrdinalIgnoreCase);
                if (found == -1)
                    return false;

                index = found + part.Length;
            }

            return true;
        });
    }

    public override string FormatErrorMessage(string name)
    {
        return ErrorMessage != null ? string.Format(ErrorMessage, ContentType) : string.Empty;
    }
}