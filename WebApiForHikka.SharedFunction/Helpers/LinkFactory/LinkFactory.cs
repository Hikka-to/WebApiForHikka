using Microsoft.AspNetCore.Http;

namespace WebApiForHikka.SharedFunction.Helpers.LinkFactory;

public class LinkFactory : ILinkFactory
{
    public string GetLinkForDownloadImage(HttpRequest httpRequest, string downloadImageEndpoint,
        string currentEndpointName, string imagePath)
    {
        if (string.IsNullOrWhiteSpace(imagePath))
            return string.Empty;

        var scheme = httpRequest.Scheme;

        var hostValue = httpRequest.Host.Value;

        var leftPartOfLink = GetControllerBasePath(httpRequest.Path.Value, currentEndpointName);

        var endpoint = downloadImageEndpoint.Trim('/');

        var rightPartOfLink = Path.GetFileName(imagePath.Replace('\\', '/'));

        return $"{scheme}://{hostValue}{leftPartOfLink}{endpoint}/{rightPartOfLink}";
    }

    private static string GetControllerBasePath(string? pathValue, string? currentEndpointName)
    {
        if (string.IsNullOrEmpty(pathValue))
            return "/";

        var trimmedPath = pathValue.TrimEnd('/');
        if (string.IsNullOrEmpty(trimmedPath))
            return "/";

        if (!string.IsNullOrWhiteSpace(currentEndpointName))
        {
            var endpointSegment = "/" + currentEndpointName.Trim('/');
            var segmentIndex = trimmedPath.LastIndexOf(endpointSegment, StringComparison.OrdinalIgnoreCase);
            if (segmentIndex >= 0)
            {
                var afterSegmentIndex = segmentIndex + endpointSegment.Length;
                if (afterSegmentIndex == trimmedPath.Length || trimmedPath[afterSegmentIndex] == '/')
                {
                    return trimmedPath[..(segmentIndex + 1)];
                }
            }
        }

        var lastSlashIndex = trimmedPath.LastIndexOf('/');
        return lastSlashIndex >= 0 ? trimmedPath[..(lastSlashIndex + 1)] : "/";
    }
}