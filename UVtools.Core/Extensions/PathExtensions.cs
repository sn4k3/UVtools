/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace UVtools.Core.Extensions;

public static class PathExtensions
{
    /// <summary>
    /// Checks if a path points to a network location, without accessing it.
    /// </summary>
    /// <param name="path">Path to check</param>
    /// <returns>True for Windows UNC and device paths, as devices can also redirect to a network location.
    /// Always false on other systems, where network locations are mounted as regular directories.</returns>
    public static bool IsNetworkPath(string? path)
    {
        if (!OperatingSystem.IsWindows() || path is null || path.Length < 2) return false;

        // Windows accepts any combination of both separators
        return (path[0] is '\\' or '/' && path[1] is ('\\' or '/'))
               || path.StartsWith(@"\??\", StringComparison.Ordinal);
    }

    /// <summary>
    /// Replaces line breaks and invisible or bidirectional characters, so an untrusted path can't forge the message where it is shown.
    /// </summary>
    /// <param name="path">Path to sanitize</param>
    /// <returns>The path safe to display</returns>
    public static string SanitizeForDisplay(string path)
    {
        return string.Create(path.Length, path, static (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                span[i] = char.GetUnicodeCategory(source[i]) is UnicodeCategory.Control or UnicodeCategory.Format
                    or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                    ? '\uFFFD'
                    : source[i];
            }
        });
    }

    public static string GetFileNameStripAllExtensions(string path)
    {
        path = Path.GetFileName(path);
        if(string.IsNullOrEmpty(path)) return string.Empty;
        var splitPath = path.Split('.', 2, StringSplitOptions.TrimEntries);
        return splitPath.Length == 0 ? string.Empty : splitPath[0];
    }

    public static string GetFileNameStripExtensions(string path, IEnumerable<string> extensions, out string strippedExtension)
    {
        strippedExtension = string.Empty;
        path = Path.GetFileName(path);
        if (string.IsNullOrEmpty(path)) return string.Empty;
        foreach (var extension in extensions)
        {
            var dotExtension = $".{extension}";
            if (!path.EndsWith(dotExtension, StringComparison.OrdinalIgnoreCase)) continue;
            strippedExtension = extension;
            return path[..^dotExtension.Length];
        }

        return path;
    }

    /// <summary>
    /// Gets a temporary directory path
    /// </summary>
    /// <param name="prepend">Prepend a string to temporary directory name</param>
    /// <param name="createDirectory">True to create that directory, otherwise false</param>
    /// <returns>The temporary directory path</returns>
    public static string GetTemporaryDirectory(string? prepend, bool createDirectory = false)
    {
        string tempDirectory = Path.Combine(Path.GetTempPath(), $"{prepend}{Path.GetRandomFileName()}");
        if (createDirectory) Directory.CreateDirectory(tempDirectory);
        return tempDirectory;
    }

    /// <summary>
    /// Gets a temporary directory path
    /// </summary>
    /// <param name="createDirectory">True to create that directory, otherwise false</param>
    /// <returns>The temporary directory path</returns>
    public static string GetTemporaryDirectory(bool createDirectory = false) =>
        GetTemporaryDirectory(null, createDirectory);

    public static string GetTemporaryFilePathWithFilename(string fileName)
    {
        var path = Path.GetTempPath();
        return Path.Combine(path, fileName);
    }

    /// <summary>
    /// Gets a temporary file with a extension and a prepend string
    /// </summary>
    /// <param name="extension">Extension name without the dot (.)</param>
    /// <param name="prepend">Optional prepend file name</param>
    /// <returns></returns>
    public static string GetTemporaryFilePathWithExtension(string extension, string? prepend = null)
    {
        var path = Path.GetTempPath();
        var fileName = $"{prepend}{Guid.NewGuid()}.{extension}";
        return Path.Combine(path, fileName);
    }
}