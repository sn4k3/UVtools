/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Serialization;
using UVtools.Core.Extensions;
using UVtools.Core.Operations;
using Xunit;

namespace UVtools.Tests;

public class OperationReferencedPathsTests
{
    private const string NetworkPath = @"\\server\share\file.png";

    [Theory]
    [InlineData("OperationLithophane", "<FilePath>{0}</FilePath>")]
    [InlineData("OperationLayerImport", "<Files><GenericFileRepresentation><FilePath>{0}</FilePath></GenericFileRepresentation></Files>")]
    [InlineData("OperationPCBExposure", "<Files><PCBExposureFile><FilePath>{0}</FilePath></PCBExposureFile></Files>")]
    [InlineData("OperationPCBExposure", "<FileArray><string>{0}</string></FileArray>")]
    [InlineData("OperationLayerExportImage", "<OutputFolder>{0}</OutputFolder>")]
    [InlineData("OperationLayerExportImage", "<Filename>{0}</Filename>")]
    [InlineData("OperationLayerExportGif", "<FilePath>{0}</FilePath>")]
    public void DeserializedPathsAreReported(string name, string content)
    {
        var settingsPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.uvtop");
        try
        {
            File.WriteAllText(settingsPath, $"<{name}>{string.Format(content, NetworkPath)}</{name}>");
            var operation = Operation.Deserialize(settingsPath);

            Assert.NotNull(operation);
            Assert.Contains(NetworkPath, operation.GetReferencedPaths());
        }
        finally
        {
            File.Delete(settingsPath);
        }
    }

    [Fact]
    public void EveryOperationWithSerializedPathsReportsThem()
    {
        // OperationScripting asks for its own confirmation before accessing the script
        var missing = typeof(Operation).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(Operation)) && type != typeof(OperationScripting))
            .Where(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Any(property =>
                property.SetMethod is { IsPublic: true }
                && property.GetCustomAttribute<XmlIgnoreAttribute>() is null
                && (property.Name == "Files" || (property.PropertyType == typeof(string)
                    && (property.Name.Contains("Path") || property.Name.Contains("Folder") || property.Name.Contains("Directory"))))))
            .Where(type => type.GetMethod(nameof(Operation.GetReferencedPaths))!.DeclaringType == typeof(Operation))
            .Select(type => type.Name);

        Assert.Empty(missing);
    }

    [Theory]
    [InlineData(@"\\server\share", true)]
    [InlineData("//server/share", true)]
    [InlineData(@"\/server\share", true)]
    [InlineData(@"\\?\UNC\server\share", true)]
    [InlineData(@"\??\UNC\server\share", true)]
    [InlineData(@"C:\folder\file.png", false)]
    [InlineData(@"\folder\file.png", false)]
    [InlineData("file.png", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsNetworkPathDetectsWindowsRemotePaths(string? path, bool expected)
    {
        Assert.Equal(expected && OperatingSystem.IsWindows(), PathExtensions.IsNetworkPath(path));
    }
}
