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
using UVtools.Core.FileFormats;
using UVtools.Core.Layers;
using UVtools.Core.Objects;
using UVtools.Core.Operations;
using UVtools.Core.Suggestions;
using Xunit;

namespace UVtools.Tests;

public class LayerHeightPrecisionTests
{
    [Fact]
    public void DynamicLayerHeight_IncludesTheMaximumHeightInTheAutomaticExposureTable()
    {
        using var file = CreateFile();
        var operation = new OperationDynamicLayerHeight(file);

        Assert.Equal(0.10m, operation.MaximumLayerHeight);
        Assert.Equal(new[] { 0.05m, 0.10m }, operation.AutomaticExposureTable.Select(item => item.LayerHeight));
    }

    [Fact]
    public void DynamicLayerHeight_UsesTheExposureForTheStackedLayerHeight()
    {
        using var file = CreateFile();
        var operation = new OperationDynamicLayerHeight(file)
        {
            MaximumLayerHeight = 0.10m,
            CacheRAMSize = 0.1m,
            ExposureSetType = OperationDynamicLayerHeight.ExposureSetTypes.Manual,
            LayerIndexStart = 0,
            LayerIndexEnd = file.LastLayerIndex
        };
        var stackedExposure = operation.ManualExposureTable.Single(item => item.LayerHeight == 0.10m);
        stackedExposure.BottomExposure = 22;
        stackedExposure.Exposure = 3;

        Assert.True(operation.Execute());

        Assert.Equal(6u, file.LayerCount);
        Assert.All(file, layer => Assert.Equal(0.10f, layer.LayerHeight));
        Assert.Equal(22f, file[0].ExposureTime);
        Assert.All(file.Skip(1), layer => Assert.Equal(3f, layer.ExposureTime));
    }

    [Fact]
    public void LayerReHeight_FindsTheSplitAndMergePresetsForFiftyMicronLayers()
    {
        using var file = CreateFile();
        var operation = new OperationLayerReHeight(file);

        Assert.Contains(operation.Presets, preset => preset.LayerHeight == 0.025m && preset.LayerCount == 24);
        Assert.Contains(operation.Presets, preset => preset.LayerHeight == 0.10m && preset.LayerCount == 6);
    }

    [Fact]
    public void ExposureFinder_PatternModelUsesBothExposuresForTheFileLayerHeight()
    {
        using var file = CreateFile();
        var operation = new OperationCalibrateExposureFinder(file)
        {
            PatternModel = true,
            MultipleExposures = true,
            PatternModelTextEnabled = false,
            ExposureTable = [new ExposureItem(0.05m, 20, 2.7m), new ExposureItem(0.05m, 25, 3.2m)]
        };

        Assert.True(operation.Execute());

        Assert.Contains(file, layer => layer.ExposureTime == 2.7f && layer.NonZeroPixelCount > 0);
        Assert.Contains(file, layer => layer.ExposureTime == 3.2f && layer.NonZeroPixelCount > 0);
    }

    [Fact]
    public void WaitBeforeCure_KeepsTheCutoffLayerInTheBottomGroup()
    {
        using var file = CreateFile();
        var suggestion = new SuggestionWaitTimeBeforeCure
        {
            SlicerFile = file,
            SetType = SuggestionWaitTimeBeforeCure.SuggestionWaitTimeBeforeCureSetType.Fixed,
            BottomHeight = 0.10m,
            FixedBottomWaitTimeBeforeCure = 13,
            FixedWaitTimeBeforeCure = 1,
            WaitTimeBeforeCureTransitionLayerCount = 2
        };

        var waitTimes = file.Take(5).Select(layer => suggestion.CalculateWaitTime(layer));

        Assert.Equal(new[] { 13f, 13f, 9f, 5f, 1f }, waitTimes);
    }

    [Theory]
    [InlineData(0.03f, true)]
    [InlineData(0.10f, true)]
    [InlineData(0.029f, false)]
    [InlineData(0.101f, false)]
    public void LayerHeightSuggestion_IncludesBothRecommendedLimits(float layerHeight, bool expectedApplied)
    {
        using var file = CreateFile(layerHeight);
        var suggestion = new SuggestionLayerHeight { SlicerFile = file };

        Assert.Equal(expectedApplied, suggestion.IsApplied);
    }

    [Fact]
    public void Infill_PreservesTheFloorAtAnExactLayerBoundary()
    {
        using var file = CreateFile();
        var floorPixelCount = file[1].NonZeroPixelCount;
        var interiorPixelCount = file[4].NonZeroPixelCount;
        var operation = new OperationInfill(file)
        {
            LayerIndexStart = 1,
            LayerIndexEnd = 4,
            InfillType = OperationInfill.InfillAlgorithm.Pillars,
            FloorCeilThickness = 0.10m,
            WallThickness = 4,
            InfillThickness = 8,
            InfillSpacing = 32
        };

        Assert.True(operation.Execute());

        Assert.Equal(floorPixelCount, file[1].NonZeroPixelCount);
        Assert.InRange(file[4].NonZeroPixelCount, 1u, interiorPixelCount - 1);
    }

    [Fact]
    public void CalibrationTools_ReadTheInheritedLayerHeightAtMicronPrecision()
    {
        using var file = CreateFile(0.03f);

        Assert.Equal(30, new OperationCalibrateBloomingEffect(file).Microns);
        Assert.Equal(30, new OperationCalibrateElephantFoot(file).Microns);
        Assert.Equal(30, new OperationCalibrateExposureFinder(file).Microns);
        Assert.Equal(30, new OperationCalibrateGrayscale(file).Microns);
        Assert.Equal(30, new OperationCalibrateLiftHeight(file).Microns);
        Assert.Equal(30, new OperationCalibrateStressTower(file).Microns);
        Assert.Equal(30, new OperationCalibrateTolerance(file).Microns);
        Assert.Equal(30, new OperationCalibrateXYZAccuracy(file).Microns);
    }

    [Fact]
    public void StressTower_PreservesTheRequestedModelHeightWithAnInheritedLayerHeight()
    {
        using var file = CreateFile();
        var operation = new OperationCalibrateStressTower(file)
        {
            BaseHeight = 1,
            BodyHeight = 2,
            CeilHeight = 1,
            BaseDiameter = 20,
            EnableAntiAliasing = false
        };

        Assert.True(operation.Execute());

        Assert.Equal(80u, file.LayerCount);
        Assert.Equal(4f, file[file.LastLayerIndex].PositionZ);
    }

    [Fact]
    public void BloomingEffect_DoesNotAddALayerAtAnExactObjectHeight()
    {
        using var file = CreateFile(0.03f);
        var operation = new OperationCalibrateBloomingEffect(file)
        {
            ObjectHeight = 0.30m,
            ObjectDiameter = 100,
            ObjectCount = 1,
            LeftRightMargin = 20,
            TopBottomMargin = 20
        };

        Assert.True(operation.Execute());

        Assert.Equal(1.35f, file[file.LastLayerIndex].PositionZ);
    }

    [Fact]
    public void Lithophane_DoesNotAddALayerAtAnExactModelHeight()
    {
        using var image = new TempFile("P2\n4 4\n255\n32 64 96 128\n64 96 128 160\n96 128 160 192\n128 160 192 255\n", ".pgm");
        using var file = CreateFile(0.03f);
        var operation = new OperationLithophane(file)
        {
            FilePath = image.Path,
            SeparateGrayscalePixels = false,
            BaseType = OperationLithophane.LithophaneBaseType.None,
            LithophaneHeight = 0.30m,
            InvertColor = false
        };

        Assert.True(operation.Execute());

        Assert.Equal(10u, file.LayerCount);
        Assert.Equal(0.30f, file[file.LastLayerIndex].PositionZ);
    }

    [Fact]
    public void Timelapse_PreservesTheRequestedLayerInterval()
    {
        using var file = CreateFile();
        var operation = new OperationTimelapse(file) { RaiseEachNthLayers = 2 };

        Assert.Equal(0.10m, operation.RaiseEachNthHeight);
        Assert.Equal((ushort)2, operation.RaiseEachNthLayers);
    }

    [Fact]
    public void Timelapse_RaisesAtEveryExactHeightInterval()
    {
        using var file = CreateFile(0.02f);
        var operation = new OperationTimelapse(file)
        {
            RaisePositionZ = 10,
            RaiseEachNthLayers = 2,
            LayerIndexStart = 0,
            LayerIndexEnd = file.LastLayerIndex
        };

        Assert.True(operation.Execute());

        Assert.Equal(new uint[] { 2, 4, 6, 8, 10 }, file.Where(layer => layer.LiftHeightTotal > 2).Select(layer => layer.Index));
    }

    [Fact]
    public void BottomLayerSuggestion_UsesFiveLayersForAnExactFiveLayerHeight()
    {
        using var file = CreateFile(0.04f);
        var suggestion = new SuggestionBottomLayerCount { SlicerFile = file, TargetBottomHeight = 0.20m };

        Assert.Equal((ushort)5, suggestion.BottomLayerCountValue);
    }

    [Theory]
    [InlineData(0.10f, true)]
    [InlineData(0.11f, false)]
    public void WaitTimeSuggestions_CheckTheConfiguredInclusiveMaximum(float waitTime, bool expectedApplied)
    {
        using var file = CreateFile();
        file.BottomWaitTimeBeforeCure = file.WaitTimeBeforeCure = waitTime;
        file.BottomWaitTimeAfterCure = file.WaitTimeAfterCure = waitTime;
        foreach (var layer in file)
        {
            layer.WaitTimeBeforeCure = waitTime;
            layer.WaitTimeAfterCure = waitTime;
        }

        var before = new SuggestionWaitTimeBeforeCure
        {
            SlicerFile = file,
            ApplyWhen = Suggestion.SuggestionApplyWhen.OutsideLimits,
            MinimumBottomWaitTimeBeforeCure = 0,
            MinimumWaitTimeBeforeCure = 0,
            MaximumBottomWaitTimeBeforeCure = 0.10m,
            MaximumWaitTimeBeforeCure = 0.10m
        };
        var after = new SuggestionWaitTimeAfterCure
        {
            SlicerFile = file,
            ApplyWhen = Suggestion.SuggestionApplyWhen.OutsideLimits,
            MinimumBottomWaitTimeAfterCure = 0,
            MinimumWaitTimeAfterCure = 0,
            MaximumBottomWaitTimeAfterCure = 0.10m,
            MaximumWaitTimeAfterCure = 0.10m
        };

        Assert.Equal(expectedApplied, before.IsApplied);
        Assert.Equal(expectedApplied, after.IsApplied);
    }

    [Fact]
    public void ZOffset_AllowsMovingTheFirstLayerExactlyToZero()
    {
        using var file = CreateFile(0.03f);
        var operation = new OperationLayerReHeight(file)
        {
            LayerIndexStart = 0,
            LayerIndexEnd = 0,
            Method = OperationLayerReHeight.OperationLayerReHeightMethod.OffsetPositionZ,
            PositionZOffset = -0.03m
        };

        Assert.True(operation.Execute());

        Assert.Equal(0f, file[0].PositionZ);
        Assert.Equal(0.06f, file[1].PositionZ);
    }

    [Fact]
    public void PixelsFromMillimeters_TruncatesAtTheIntendedPixelBoundary()
    {
        var slicer = new Core.Slicer.Slicer(new Size(127, 127), new SizeF(10, 10));

        Assert.Equal(127u, slicer.PixelsFromMillimetersX(10));
        Assert.Equal(127u, slicer.PixelsFromMillimetersY(10));
        Assert.Equal(127u, slicer.PixelsFromMillimeters(10));
        Assert.Equal(126u, slicer.PixelsFromMillimeters(9.99m));
    }

    [Fact]
    public void CtbExposureTimes_PreserveHundredthSecondMidpointRounding()
    {
        using var ctb = new ChituboxFile { Version = 4 };
        ctb.ExposureTime = 2.675f;
        ctb.BottomExposureTime = 1.005f;
        Assert.Equal(2.68f, ctb.ExposureTime);
        Assert.Equal(1.01f, ctb.BottomExposureTime);

        using var encryptedCtb = new CTBEncryptedFile { Version = 4 };
        encryptedCtb.ExposureTime = 2.675f;
        encryptedCtb.BottomExposureTime = 1.005f;
        Assert.Equal(2.68f, encryptedCtb.ExposureTime);
        Assert.Equal(1f, encryptedCtb.BottomExposureTime);
    }

    [Fact]
    public void TransitionExposure_PreservesHundredthSecondMidpointRounding()
    {
        Assert.Equal(1.43f, FileFormat.GetTransitionStepTime(25, 2.2f, 15));
        Assert.Equal(1.42f, FileFormat.GetTransitionStepTime(25, 2.21f, 15));
    }

    private static CTBEncryptedFile CreateFile(float layerHeight = 0.05f)
    {
        var file = new CTBEncryptedFile
        {
            Version = 4,
            Resolution = new Size(512, 384),
            DisplayWidth = 51.2f,
            DisplayHeight = 38.4f,
            LayerHeight = layerHeight,
            BottomLayerCount = 1,
            BottomExposureTime = 20,
            ExposureTime = 2,
            LiftHeight = 2,
            TransitionLayerCount = 0
        };

        using var mat = new Mat(file.Resolution, DepthType.Cv8U, 1);
        mat.SetTo(new MCvScalar(0));
        CvInvoke.Rectangle(mat, new Rectangle(128, 128, 128, 128), new MCvScalar(255), -1);
        var layers = new Layer[12];
        for (var index = 0; index < layers.Length; index++)
        {
            layers[index] = new Layer((uint)index, mat, file)
            {
                PositionZ = (index + 1) * layerHeight,
                ExposureTime = index == 0 ? 20 : 2
            };
        }

        file.Init(layers);
        return file;
    }
}
