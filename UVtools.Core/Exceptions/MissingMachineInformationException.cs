/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System.IO;

namespace UVtools.Core.Exceptions;

/// <summary>
/// Thrown while decoding a file that does not store the resolution and/or display size required to generate the
/// layer images. Decode the file again with <see cref="FileFormats.FileFormat.FallbackMachine"/> set to supply them.
/// </summary>
public class MissingMachineInformationException : FileLoadException
{
    /// <summary>
    /// Gets the machine name stored in the file, if any
    /// </summary>
    public string? MachineName { get; }

    public MissingMachineInformationException(string? message, string? fileName, string? machineName = null) : base(message, fileName)
    {
        MachineName = machineName;
    }
}
