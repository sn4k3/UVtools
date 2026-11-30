/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System;
using System.Drawing;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using UVtools.Core.Layers;
using Xunit;

namespace UVtools.Tests;

public class LayerCompressionCodecTests
{
    public static TheoryData<LayerCompressionCodec> Codecs => new(Enum.GetValues<LayerCompressionCodec>());

    private static Mat CreateAntiAliasedLayerImage(Size resolution)
    {
        var mat = new Mat(resolution, DepthType.Cv8U, 1);
        mat.SetTo(new MCvScalar(0));
        CvInvoke.Circle(mat, new Point(200, 200), 80, new MCvScalar(255), -1, LineType.AntiAlias);
        CvInvoke.Rectangle(mat, new Rectangle(400, 120, 60, 30), new MCvScalar(128), -1);
        return mat;
    }

    private static void AssertSamePixels(Mat expected, Mat actual)
    {
        Assert.Equal(expected.Size, actual.Size);
        Assert.Equal(expected.Depth, actual.Depth);
        Assert.Equal(expected.NumberOfChannels, actual.NumberOfChannels);
        using var diff = new Mat();
        CvInvoke.AbsDiff(expected, actual, diff);
        Assert.Equal(0, CvInvoke.CountNonZero(diff));
    }

    [Theory]
    [MemberData(nameof(Codecs))]
    public void LayerImageRoundTripsLosslessly(LayerCompressionCodec codec)
    {
        using var slicerFile = PcbFixtures.CreateSlicerFile();
        using var source = CreateAntiAliasedLayerImage(slicerFile.Resolution);

        var layer = new Layer(0, source, slicerFile, codec);
        slicerFile.Init([layer]);

        Assert.Equal(codec, layer.CompressionCodec);
        using var decoded = layer.LayerMat;
        AssertSamePixels(source, decoded);

        using var fromPng = new Mat();
        CvInvoke.Imdecode(layer.CompressedPngBytes, ImreadModes.Grayscale, fromPng);
        AssertSamePixels(source, fromPng);
    }
}
