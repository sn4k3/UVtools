/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System;
using System.IO;
using UVtools.Core.Operations;
using Xunit;

namespace UVtools.Tests;

public class OperationScriptingTests
{
    [Fact]
    public void DeserializeDoesNotAccessTheScriptPath()
    {
        // The path is only kept when missing if the setter does not probe it
        var scriptPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.csx");

        var operation = Deserialize(scriptPath);

        Assert.Equal(scriptPath, operation.FilePath);
        Assert.False(operation.CanExecute);
    }

    [Fact]
    public void DeserializeDoesNotRunTheScript()
    {
        var scriptPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.csx");
        var markerPath = scriptPath + ".marker";
        try
        {
            File.WriteAllText(scriptPath, $"System.IO.File.WriteAllText(@\"{markerPath}\", \"ran\");");

            var operation = Deserialize(scriptPath);

            Assert.Equal(scriptPath, operation.FilePath);
            Assert.False(operation.CanExecute);
            Assert.False(File.Exists(markerPath));
        }
        finally
        {
            File.Delete(scriptPath);
            File.Delete(markerPath);
        }
    }

    [Fact]
    public void FilePathRejectsOtherExtensions()
    {
        Assert.Null(new OperationScripting { FilePath = "script.exe" }.FilePath);
    }

    private static OperationScripting Deserialize(string scriptPath)
    {
        var settingsPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.uvtop");
        try
        {
            File.WriteAllText(settingsPath,
                $"<OperationScripting><FilePath>{scriptPath}</FilePath></OperationScripting>");
            return Assert.IsType<OperationScripting>(Operation.Deserialize(settingsPath));
        }
        finally
        {
            File.Delete(settingsPath);
        }
    }
}
