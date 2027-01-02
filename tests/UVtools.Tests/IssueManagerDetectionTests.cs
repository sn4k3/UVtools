/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using UVtools.Core.FileFormats;
using UVtools.Core.Layers;
using UVtools.Core.Operations;
using Xunit;

namespace UVtools.Tests;

public class IssueManagerDetectionTests
{
    private static FileFormat CreateFile(Size resolution, params Rectangle[][] shapes)
    {
        var file = PcbFixtures.CreateSlicerFile();
        file.Resolution = resolution;
        var layers = new Layer[shapes.Length];
        for (var i = 0; i < layers.Length; i++)
        {
            using var mat = new Mat(resolution, DepthType.Cv8U, 1);
            mat.SetTo(new MCvScalar(0));
            for (var j = 0; j < shapes[i].Length; j++)
            {
                var rect = shapes[i][j];
                var value = j % 2 == 0 ? 255 : 0;
                using var roi = new Mat(mat, rect);
                roi.SetTo(new MCvScalar(value));
            }

            layers[i] = new Layer((uint)i, mat, file);
        }

        file.Init(layers);
        return file;
    }

    [Fact]
    public void RightMarginIsMeasuredFromTheImageEdge()
    {
        using var file = CreateFile(new Size(100, 100), [new Rectangle(90, 30, 9, 10)]);
        var config = new IssuesDetectionConfiguration();
        config.DisableAll();
        config.TouchingBoundConfig.Enabled = true;

        var issue = Assert.Single(file.IssueManager.DetectIssues(config));

        Assert.Equal(new Rectangle(95, 30, 4, 10), issue.BoundingRectangle);
        Assert.Equal(40u, issue.PixelCount);
    }

    [Theory]
    [InlineData(9, 0)]
    [InlineData(0, 9)]
    [InlineData(32, 32)]
    public void OverlappingMarginsReportEachPixelOnce(byte horizontal, byte vertical)
    {
        using var file = CreateFile(new Size(16, 16), [new Rectangle(0, 0, 16, 16)]);
        var config = new IssuesDetectionConfiguration();
        config.DisableAll();
        config.TouchingBoundConfig.Enabled = true;
        config.TouchingBoundConfig.MarginLeft = config.TouchingBoundConfig.MarginRight = horizontal;
        config.TouchingBoundConfig.MarginTop = config.TouchingBoundConfig.MarginBottom = vertical;

        var issue = Assert.Single(file.IssueManager.DetectIssues(config));

        Assert.Equal(256u, issue.PixelCount);
        Assert.Equal(new Rectangle(0, 0, 16, 16), issue.BoundingRectangle);
    }

    [Fact]
    public void PrintHeightChecksEarlierLayersAboveTheLimit()
    {
        using var file = CreateFile(new Size(100, 100), [], [], []);
        file.MachineZ = 10;
        file[0].PositionZ = 1;
        file[1].PositionZ = 11;
        file[2].PositionZ = 10;
        var config = new IssuesDetectionConfiguration();
        config.DisableAll();
        config.PrintHeightConfig.Enabled = true;

        var issue = Assert.Single(file.IssueManager.DetectIssues(config));

        Assert.Equal(1u, Assert.Single(issue).LayerIndex);
    }

    [Fact]
    public void MultipleRegionsOnOneLayerHaveAnArea()
    {
        using var file = CreateFile(new Size(100, 100), [new Rectangle(2, 2, 20, 6)]);
        var issue = new MainIssue(MainIssue.IssueType.ResinTrap,
            [new Issue(file[0], new Rectangle(2, 2, 5, 2)), new Issue(file[0], new Rectangle(20, 2, 4, 3))]);

        Assert.Equal('²', issue.AreaChar);
        Assert.Equal(22, issue.Area);
    }

    [Fact]
    public async Task CancellationReleasesPausedDetection()
    {
        using var file = CreateFile(new Size(100, 100), [new Rectangle(10, 10, 30, 30)]);
        using var progress = new OperationProgress { IsPaused = true };
        var task = Task.Run(() => file.IssueManager.DetectIssues(progress: progress));
        try
        {
            await progress.TokenSource.CancelAsync();
            Assert.Empty(await task.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        finally
        {
            progress.IsPaused = false;
            await task;
        }
    }

    [Fact]
    public void NestedOverhangAreaAddsMaterialInsideHoles()
    {
        using var file = CreateFile(new Size(100, 100), [new Rectangle(80, 80, 10, 10)],
            [new Rectangle(10, 10, 60, 60), new Rectangle(20, 20, 40, 40), new Rectangle(30, 30, 20, 20)]);
        var config = new IssuesDetectionConfiguration();
        config.DisableAll();
        config.OverhangConfig.Enabled = true;
        config.OverhangConfig.ErodeIterations = 1;

        var issues = file.IssueManager.DetectIssues(config);
        var outer = Assert.Single(issues, issue => Assert.IsType<IssueOfContours>(Assert.Single(issue)).Contours.Length == 3);
        var contours = Assert.IsType<IssueOfContours>(Assert.Single(outer)).Contours;
        var areas = contours.Select(points =>
        {
            using var vector = new VectorOfPoint(points);
            return CvInvoke.ContourArea(vector);
        }).ToArray();

        Assert.Equal(areas[0] - areas[1] + areas[2], outer.Area);
    }
}
