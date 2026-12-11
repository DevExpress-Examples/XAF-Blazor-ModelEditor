using System;
using System.Globalization;
using System.Linq;
using System.Net;
using Microsoft.AspNetCore.Http;

namespace DevExpress.ExpressApp.ModelEditor.Blazor.Internal {
    static class ModelEditorLocalRequests {
        internal static bool IsLocal(HttpContext request, out string? originOfAnotherHost, out bool sameOriginWithoutOriginOrReferer) {
            originOfAnotherHost = null;
            sameOriginWithoutOriginOrReferer = false;
            IPAddress? remote = request.Connection.RemoteIpAddress;
            if(remote != null && !IPAddress.IsLoopback(remote) && !remote.Equals(request.Connection.LocalIpAddress)) {
                return false;
            }
            if(!IsThisMachinesHost(request.Request.Host.Host, request.Connection.LocalIpAddress) || IsNavigation(request.Request.Headers)) {
                return false;
            }
            string? otherOrigin = null;
            bool ofThisHost = false;
            foreach(string? address in request.Request.Headers.Origin.Concat(request.Request.Headers.Referer)) {
                if(!Uri.TryCreate(address, UriKind.Absolute, out Uri? addressUri)) {
                    return false;
                }
                if(IsRequestsHost(request, addressUri)) {
                    ofThisHost = true;
                }
                else {
                    otherOrigin ??= addressUri.Host + ":" + addressUri.Port.ToString(CultureInfo.InvariantCulture);
                }
            }
            bool sameOrigin = false;
            foreach(string? site in request.Request.Headers["Sec-Fetch-Site"]) {
                if(IsHeaderValue(site, "same-origin")) {
                    sameOrigin = true;
                }
                else if(!IsHeaderValue(site, "none")) {
                    return false;
                }
            }
            foreach(string? value in request.Request.Headers["X-Original-For"]) {
                if(!IsForwardedForLoopback(value ?? string.Empty)) {
                    return false;
                }
            }
            foreach(string? value in request.Request.Headers["X-Forwarded-For"]) {
                foreach(string address in (value ?? string.Empty).Split(',')) {
                    if(!IsForwardedForLoopback(address)) {
                        return false;
                    }
                }
            }
            foreach(string? value in request.Request.Headers["Forwarded"]) {
                foreach(string pair in (value ?? string.Empty).Split(',', ';')) {
                    string parameter = pair.Trim();
                    if(parameter.StartsWith("for=", StringComparison.OrdinalIgnoreCase) && !IsForwardedForLoopback(parameter[4..].Trim('"'))) {
                        return false;
                    }
                }
            }
            originOfAnotherHost = otherOrigin;
            sameOriginWithoutOriginOrReferer = sameOrigin && otherOrigin == null && !ofThisHost;
            return otherOrigin == null && ofThisHost;
        }
        static bool IsNavigation(IHeaderDictionary headers) {
            foreach(string? mode in headers["Sec-Fetch-Mode"]) {
                if(IsHeaderValue(mode, "navigate")) {
                    return true;
                }
            }
            foreach(string? destination in headers["Sec-Fetch-Dest"]) {
                if(IsHeaderValue(destination, "document")) {
                    return true;
                }
            }
            return false;
        }
        static bool IsRequestsHost(HttpContext request, Uri origin) {
            return string.Equals(origin.Host, request.Request.Host.Host, StringComparison.OrdinalIgnoreCase) && origin.Port == GetPort(request);
        }
        static int GetPort(HttpContext request) {
            return request.Request.Host.Port ?? (request.Request.IsHttps ? 443 : 80);
        }
        internal static string GetHostAndPort(HttpContext request) {
            return request.Request.Host.Host + ":" + GetPort(request).ToString(CultureInfo.InvariantCulture);
        }
        static bool IsHeaderValue(string? value, string expected) {
            return string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
        }
        const string LocalhostName = "localhost";
        static bool IsThisMachinesHost(string? host, IPAddress? localAddress) {
            if(string.IsNullOrEmpty(host)) {
                return false;
            }
            if(string.Equals(host, LocalhostName, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
            string address = host.Length > 2 && host.StartsWith('[') && host.EndsWith(']') ? host[1..^1] : host;
            if(!IPAddress.TryParse(address, out IPAddress? parsed)) {
                return false;
            }
            return IPAddress.IsLoopback(parsed) || (localAddress != null && GetUnmapped(parsed).Equals(GetUnmapped(localAddress)));
        }
        static IPAddress GetUnmapped(IPAddress address) {
            return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        }
        static bool IsForwardedForLoopback(string forwarded) {
            string address = forwarded.Trim();
            if(address.StartsWith('[')) {
                int end = address.IndexOf(']');
                address = end > 0 ? address[1..end] : address;
            }
            else {
                int colon = address.IndexOf(':');
                if(colon > 0 && colon == address.LastIndexOf(':')) {
                    address = address[..colon];
                }
            }
            return IPAddress.TryParse(address, out IPAddress? parsed) && IPAddress.IsLoopback(parsed);
        }
    }
}
