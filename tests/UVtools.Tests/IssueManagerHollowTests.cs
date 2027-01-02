/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using System.Drawing;
using System.Linq;
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using UVtools.Core.Layers;
using Xunit;

namespace UVtools.Tests;

public class IssueManagerHollowTests
{
    // The fixture layers are 0.05 mm tall
    [Theory]
    [InlineData(true, 10, 1, false)] // Raft gap
    [InlineData(true, 20, 1, false)] // At the limit
    [InlineData(true, 21, 1, true)] // Above the limit
    [InlineData(true, 10, 0, true)] // Limit disabled
    [InlineData(false, 10, 1, true)] // Same shallow cup away from the plate
    public void ShallowSuctionCupOnPlateIsIgnored(bool onPlate, int cupLayers, int limit, bool reported)
    {
        using var file = PcbFixtures.CreateSlicerFile();
        var floor = onPlate ? 0 : 1;
        var layers = new Layer[floor + cupLayers];
        for (var layer = 0; layer < layers.Length; layer++)
        {
            using var mat = new Mat(file.Resolution, DepthType.Cv8U, 1);
            mat.SetTo(new MCvScalar(0));
            CvInvoke.Rectangle(mat, new Rectangle(25, 25, 200, 125), new MCvScalar(255), -1);
            if (layer >= floor) CvInvoke.Rectangle(mat, new Rectangle(50, 60, 125, 40), new MCvScalar(0), -1);
            layers[layer] = new Layer((uint)layer, mat, file);
        }
        file.Init(layers);

        var config = new IssuesDetectionConfiguration();
        config.DisableAll();
        config.ResinTrapConfig.Enabled = true;
        config.ResinTrapConfig.MaximumHeightToIgnoreSuctionCupOnPlate = limit;

        var issues = file.IssueManager.DetectIssues(config);
        if (!reported)
        {
            Assert.Empty(issues);
            return;
        }

        var issue = Assert.Single(issues);
        Assert.Equal(MainIssue.IssueType.SuctionCup, issue.Type);
        Assert.Equal((uint)floor, issue.StartLayerIndex);
        Assert.Equal(cupLayers * 0.05f, issue.TotalHeight, 3);
    }

    [Theory]
    [InlineData(false, MainIssue.IssueType.ResinTrap)]
    [InlineData(true, MainIssue.IssueType.SuctionCup)]
    public void BranchingHollowIsOneIssue(bool openAtTop, MainIssue.IssueType expectedType)
    {
        using var file = PcbFixtures.CreateSlicerFile();
        var layers = new Layer[4];
        var solid = new MCvScalar(255);
        var empty = new MCvScalar(0);
        for (var layer = 0; layer < layers.Length; layer++)
        {
            using var mat = new Mat(file.Resolution, DepthType.Cv8U, 1);
            mat.SetTo(empty);
            CvInvoke.Rectangle(mat, new Rectangle(25, 25, 200, 125), solid, -1);
            if (layer == 1)
            {
                CvInvoke.Rectangle(mat, new Rectangle(50, 60, 35, 40), empty, -1);
                CvInvoke.Rectangle(mat, new Rectangle(140, 60, 35, 40), empty, -1);
            }
            else if (layer == 2 || (layer == 3 && openAtTop))
            {
                CvInvoke.Rectangle(mat, new Rectangle(50, 60, 125, 40), empty, -1);
            }
            layers[layer] = new Layer((uint)layer, mat, file);
        }
        file.Init(layers);

        var config = new IssuesDetectionConfiguration();
        config.DisableAll();
        config.ResinTrapConfig.Enabled = true;
        config.ResinTrapConfig.RequiredHeightToConsiderSuctionCup = 0;

        var issue = Assert.Single(file.IssueManager.DetectIssues(config));
        Assert.Equal(expectedType, issue.Type);
        Assert.Equal(openAtTop ? new uint[] { 1, 1, 2, 3 } : [1, 1, 2],
            issue.Childs.Select(child => child.LayerIndex));
    }
}
