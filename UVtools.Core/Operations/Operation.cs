/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using Emgu.CV;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;
using EmguExtensions;
using UVtools.Core.Extensions;
using UVtools.Core.FileFormats;
using UVtools.Core.Layers;
using UVtools.Core.Managers;
using ZLinq;

namespace UVtools.Core.Operations;

public abstract partial class Operation : ObservableObject, IDisposable
{
    #region Constants

    public const string NotSupportedMessage =
        "The current printer and/or file format is not compatible with this tool.";

    public string NotSupportedTitle => $"{Title} - Unable to run";

    #endregion

    #region Enums

    public enum OperationImportFrom : byte
    {
        None,
        Profile,
        Session,
        Undo
    }

    #endregion

    #region Members

    public const byte ClassNameLength = 9;
    private FileFormat _slicerFile = null!;

    #endregion

    #region Properties

    /// <summary>
    /// Gets or sets from where this option got loaded/imported
    /// </summary>
    [XmlIgnore]
    [ObservableProperty]
    public partial OperationImportFrom ImportedFrom { get; set; } = OperationImportFrom.None;

    /// <summary>
    /// Gets or sets the parent <see cref="FileFormat"/>
    /// </summary>
    [XmlIgnore]
    public FileFormat SlicerFile
    {
        get => _slicerFile;
        set
        {
            if (!SetProperty(ref _slicerFile, value)) return;
            OriginalBoundingRectangle = _slicerFile.BoundingRectangle;
            InitWithSlicerFile();
        }
    }

    /// <summary>
    /// Gets the bounding rectangle of the model, preserved from any change during and after execution
    /// </summary>
    [XmlIgnore]
    [ObservableProperty]
    public partial Rectangle OriginalBoundingRectangle { get; set; }

    /// <summary>
    /// Gets or sets any object which is not used internally
    /// </summary>
    [XmlIgnore]
    public object? Tag { get; set; }

    /// <summary>
    /// Gets the ID name of this operation, this comes from class name with "Operation" removed
    /// </summary>
    public string Id => GetType().Name[ClassNameLength..];

    /// <summary>
    /// Gets the starting layer selection
    /// </summary>
    public virtual LayerRangeSelection StartLayerRangeSelection => LayerRangeSelection.All;

    /// <summary>
    /// Gets the last used layer range selection, returns none if custom
    /// </summary>
    [ObservableProperty]
    public partial LayerRangeSelection LayerRangeSelection { get; set; } = LayerRangeSelection.All;

    partial void OnLayerRangeSelectionChanged(LayerRangeSelection value)
    {
        if (SlicerFile is null) return;
        SelectLayers(value);
    }

    /// <summary>
    /// Gets a string representing the layer range, used with profiles
    /// </summary>
    public virtual string LayerRangeString
    {
        get
        {
            if (LayerRangeSelection == LayerRangeSelection.None)
            {
                return $" [Layers: {LayerIndexStart}-{LayerIndexEnd}]";
            }

            return $" [Layers: {LayerRangeSelection}]";
        }
    }

    /// <summary>
    /// Gets if the LayerIndexEnd selector is enabled
    /// </summary>
    public virtual bool LayerIndexEndEnabled => true;

    /// <summary>
    /// Gets if this operation should set layer range to the actual layer index on layer preview
    /// </summary>
    public virtual bool PassActualLayerIndex => false;

    /// <summary>
    /// Gets if this operation can run in a file open as partial mode
    /// </summary>
    public virtual bool CanRunInPartialMode => false;

    /// <summary>
    /// Gets if this operation can make use of ROI
    /// </summary>
    public virtual bool CanROI => true;

    /// <summary>
    /// Gets if this operation can make use maskable areas
    /// </summary>
    public virtual bool CanMask => CanROI;

    /// <summary>
    /// Gets if this operation can store profiles
    /// </summary>
    public virtual bool CanHaveProfiles => true;

    /// <summary>
    /// Gets if this operation supports cancellation
    /// </summary>
    public virtual bool CanCancel => true;

    /// <summary>
    /// Gets the icon class to show on the UI
    /// </summary>
    public virtual string IconClass => null!;

    /// <summary>
    /// Gets the title of this operation
    /// </summary>
    public virtual string Title => Id;

    /// <summary>
    /// Gets a descriptive text of this operation
    /// </summary>
    public virtual string Description => Id;

    /// <summary>
    /// Gets the Ok button text
    /// </summary>
    public virtual string ButtonOkText => Title;

    /// <summary>
    /// Gets the confirmation text for the operation
    /// </summary>
    public virtual string ConfirmationText => $"Are you sure you want to {Id}";

    /// <summary>
    /// Gets the progress window title
    /// </summary>
    public virtual string ProgressTitle => "Processing items";

    /// <summary>
    /// Gets the progress action name
    /// </summary>
    public virtual string ProgressAction => Id;

    /// <summary>
    /// Gets if this operation have a action text
    /// </summary>
    public bool HaveAction => !string.IsNullOrEmpty(ProgressAction);

    /// <summary>
    /// Gets the start layer index where operation will starts in
    /// </summary>
    public virtual uint LayerIndexStart
    {
        get;
        set
        {
            if (SlicerFile is not null)
            {
                SlicerFile.SanitizeLayerIndex(ref value);
            }

            if (!SetProperty(ref field, value)) return;
            OnPropertyChanged(nameof(LayerRangeCount));
            OnPropertyChanged(nameof(LayerRangeHaveBottoms));
        }
    }

    /// <summary>
    /// Gets the end layer index where operation will ends in
    /// </summary>
    public virtual uint LayerIndexEnd
    {
        get;
        set
        {
            if (SlicerFile is not null)
            {
                SlicerFile.SanitizeLayerIndex(ref value);
            }

            if (!SetProperty(ref field, value)) return;
            OnPropertyChanged(nameof(LayerRangeCount));
            OnPropertyChanged(nameof(LayerRangeHaveNormals));
        }
    }

    /// <summary>
    /// Gets if any bottom layer is included in the selected layer range
    /// </summary>
    public bool LayerRangeHaveBottoms => LayerIndexStart < (SlicerFile.FirstNormalLayer?.Index ?? 0);

    /// <summary>
    /// Gets if any normal layer is included in the selected layer range
    /// </summary>
    public bool LayerRangeHaveNormals => LayerIndexEnd >= (SlicerFile.FirstNormalLayer?.Index ?? 0);

    /// <summary>
    /// Gets the number of selected layers
    /// </summary>
    public uint LayerRangeCount => (uint)Math.Max(0, (int)LayerIndexEnd - LayerIndexStart + 1);

    /// <summary>
    /// Gets the name for this profile
    /// </summary>
    [ObservableProperty]
    public partial string? ProfileName { get; set; }

    /// <summary>
    /// Gets if this profile is the default to load
    /// </summary>
    [ObservableProperty]
    public partial bool ProfileIsDefault { get; set; }

    /// <summary>
    /// Gets or sets an ROI to process this operation
    /// </summary>
    [XmlIgnore]
    public Rectangle ROI
    {
        get;
        set
        {
            if (!CanROI) return;
            SetProperty(ref field, value);
        }
    } = Rectangle.Empty;

    /// <summary>
    /// Gets if there is an ROI associated
    /// </summary>
    public bool HaveROI => !ROI.IsEmpty;

    /// <summary>
    /// Gets or sets an Mask to process this operation
    /// </summary>
    [XmlIgnore]
    public Point[][]? MaskPoints
    {
        get;
        set
        {
            if (!CanMask) return;
            if (!SetProperty(ref field, value)) return;
            //if(HaveMask) ROI = Rectangle.Empty;
        }
    }

    /// <summary>
    /// Gets if there is masks associated
    /// </summary>
    public bool HaveMask => MaskPoints is not null && MaskPoints.Length > 0;

    /// <summary>
    /// Gets if there is roi or masks associated
    /// </summary>
    public bool HaveROIorMask => HaveROI || HaveMask;

    /// <summary>
    /// Gets if this operation have been executed once
    /// </summary>
    [XmlIgnore]
    public bool HaveExecuted { get; private set; }

    /// <summary>
    /// Gets if this operation have validated at least once
    /// </summary>
    [XmlIgnore]
    public bool IsValidated { get; private set; }

    /// <summary>
    /// Gets the last validation message
    /// </summary>
    [XmlIgnore]
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLastValidationSuccess))]
    public partial string? LastValidationMessage { get; private set; }

    /// <summary>
    /// Gets if the last validation pass with success
    /// </summary>
    [XmlIgnore]
    public bool IsLastValidationSuccess => string.IsNullOrWhiteSpace(LastValidationMessage);

    /// <summary>
    /// Gets or sets an report to show to the user after complete the operation with success
    /// </summary>
    [XmlIgnore]
    public string? AfterCompleteReport { get; set; }

    #endregion

    #region Constructor

    protected Operation()
    {
        LayerRangeSelection = StartLayerRangeSelection;
    }

    protected Operation(FileFormat slicerFile) : this()
    {
        _slicerFile = slicerFile;
        OriginalBoundingRectangle = slicerFile.BoundingRectangle;
        LayerIndexEnd = slicerFile.LastLayerIndex;
        SelectLayers(LayerRangeSelection);
        InitWithSlicerFile();
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets if the operation can spawn
    /// </summary>
    public bool CanSpawn => string.IsNullOrWhiteSpace(ValidateSpawn());

    /// <summary>
    /// Gets if this operation can spawn under the <see cref="SlicerFile"/>
    /// </summary>
    public virtual string? ValidateSpawn()
    {
        return null;
    }

    /// <summary>
    /// Gets if this operation can spawn under the <see cref="SlicerFile"/>
    /// </summary>
    public bool ValidateSpawn(out string? message)
    {
        message = ValidateSpawn();
        return string.IsNullOrWhiteSpace(message);
    }

    /// <summary>
    /// Validates the operation, return null or empty if validates
    /// </summary>
    /// <returns></returns>
    public virtual string? ValidateInternally()
    {
        if (!ValidateSpawn(out var message))
        {
            return message;
        }

        return null;
    }

    /// <summary>
    /// Validates the operation
    /// </summary>
    /// <returns>null or empty if validates, otherwise return a string with error message</returns>
    public string? Validate()
    {
        LastValidationMessage = ValidateInternally();
        IsValidated = true;
        return LastValidationMessage;
    }

    /// <summary>
    /// Gets if the operation is able to execute
    /// </summary>
    /// <returns></returns>
    public bool CanValidate()
    {
        return string.IsNullOrWhiteSpace(Validate());
    }

    /// <summary>
    /// Selects all layers from first to last layer
    /// </summary>
    public void SelectAllLayers()
    {
        LayerIndexStart = 0;
        LayerIndexEnd = SlicerFile.LastLayerIndex;
        LayerRangeSelection = LayerRangeSelection.All;
    }

    /// <summary>
    /// Selects one layer
    /// </summary>
    /// <param name="layerIndex">Layer index to select</param>
    public void SelectCurrentLayer(uint layerIndex)
    {
        LayerIndexStart = LayerIndexEnd = layerIndex;
        LayerRangeSelection = LayerRangeSelection.Current;
    }

    /// <summary>
    /// Selects all bottom layers
    /// </summary>
    public void SelectBottomLayers()
    {
        LayerIndexStart = 0;
        LayerIndexEnd = Math.Max(1, SlicerFile.FirstNormalLayer?.Index ?? 1) - 1u;
        LayerRangeSelection = LayerRangeSelection.Bottom;
    }

    /// <summary>
    /// Selects all normal layers
    /// </summary>
    public void SelectNormalLayers()
    {
        LayerIndexStart = SlicerFile.FirstNormalLayer?.Index ?? 0;
        LayerIndexEnd = SlicerFile.LastLayerIndex;
        LayerRangeSelection = LayerRangeSelection.Normal;
    }

    /// <summary>
    /// Select the first layer (0)
    /// </summary>
    public void SelectFirstLayer()
    {
        LayerIndexStart = LayerIndexEnd = 0;
        LayerRangeSelection = LayerRangeSelection.First;
    }

    /// <summary>
    /// Select the last layer
    /// </summary>
    public void SelectLastLayer()
    {
        LayerIndexStart = LayerIndexEnd = SlicerFile.LastLayerIndex;
        LayerRangeSelection = LayerRangeSelection.Last;
    }

    /// <summary>
    /// Selects from first to a layer index
    /// </summary>
    /// <param name="currentLayerIndex">To layer index to select</param>
    public void SelectFirstToCurrentLayer(uint currentLayerIndex)
    {
        LayerIndexStart = 0;
        LayerIndexEnd = SlicerFile.SanitizeLayerIndex(currentLayerIndex);
    }

    /// <summary>
    /// Selects from a layer index to the last layer
    /// </summary>
    /// <param name="currentLayerIndex">From layer index to select</param>
    public void SelectCurrentToLastLayer(uint currentLayerIndex)
    {
        LayerIndexStart = SlicerFile.SanitizeLayerIndex(currentLayerIndex);
        LayerIndexEnd = SlicerFile.LastLayerIndex;
    }

    /// <summary>
    /// Selects layer given a range type
    /// </summary>
    /// <param name="range"></param>
    /// <exception cref="NotImplementedException"></exception>
    public void SelectLayers(LayerRangeSelection range)
    {
        switch (range)
        {
            case LayerRangeSelection.None:
                break;
            case LayerRangeSelection.All:
                SelectAllLayers();
                break;
            case LayerRangeSelection.Current:
                //SelectCurrentLayer();
                break;
            case LayerRangeSelection.Bottom:
                SelectBottomLayers();
                break;
            case LayerRangeSelection.Normal:
                SelectNormalLayers();
                break;
            case LayerRangeSelection.First:
                SelectFirstLayer();
                break;
            case LayerRangeSelection.Last:
                SelectLastLayer();
                break;
            default:
                throw new NotImplementedException();
        }
    }


    /// <summary>
    /// Called to init the object when <see cref="SlicerFile"/> changes
    /// </summary>
    public virtual void InitWithSlicerFile()
    {
    }

    /// <summary>
    /// Clears the ROI and set to empty
    /// </summary>
    public void ClearROI()
    {
        ROI = Rectangle.Empty;
    }

    /// <summary>
    /// Clear <see cref="ROI"/> and <see cref="MaskPoints"/>
    /// </summary>
    public void ClearROIandMasks()
    {
        ClearROI();
        ClearMasks();
    }

    /// <summary>
    /// Set <see cref="ROI"/> only if not set already
    /// </summary>
    /// <param name="roi">ROI to set</param>
    public void SetROIIfEmpty(Rectangle roi)
    {
        if (HaveROI) return;
        ROI = roi;
    }

    /// <summary>
    /// Gets the <see cref="ROI"/> size, but if empty returns the file resolution size instead
    /// </summary>
    /// <returns></returns>
    public Size GetRoiSizeOrDefault()
    {
        return GetRoiSizeOrDefault(SlicerFile.Resolution);
    }

    /// <summary>
    /// Gets the <see cref="ROI"/> size, but if empty returns <paramref name="src"/> size instead
    /// </summary>
    /// <param name="src"></param>
    /// <returns></returns>
    public Size GetRoiSizeOrDefault(Mat? src)
    {
        return src is null ? GetRoiSizeOrDefault() : GetRoiSizeOrDefault(src.Size);
    }

    /// <summary>
    /// Gets the <see cref="ROI"/> size, but if empty returns the size from <paramref name="fallbackRectangle"/> instead
    /// </summary>
    /// <param name="fallbackRectangle"></param>
    /// <returns></returns>
    public Size GetRoiSizeOrDefault(Rectangle fallbackRectangle)
    {
        return GetRoiSizeOrDefault(fallbackRectangle.Size);
    }

    /// <summary>
    /// Gets the <see cref="ROI"/> size, but if empty returns the <paramref name="fallbackSize"/> instead
    /// </summary>
    /// <param name="fallbackSize"></param>
    /// <returns></returns>
    public Size GetRoiSizeOrDefault(Size fallbackSize)
    {
        return HaveROI ? ROI.Size : fallbackSize;
    }

    /// <summary>
    /// Gets the <see cref="ROI"/> size, but if empty returns the model volume bounds size instead
    /// </summary>
    /// <returns></returns>
    public Size GetRoiSizeOrVolumeSize()
    {
        return GetRoiSizeOrVolumeSize(OriginalBoundingRectangle.Size);
    }

    /// <summary>
    /// Gets the <see cref="ROI"/> size, but if empty returns the <paramref name="fallbackSize"/> instead
    /// </summary>
    /// <param name="fallbackSize"></param>
    /// <returns></returns>
    public Size GetRoiSizeOrVolumeSize(Size fallbackSize)
    {
        return HaveROI ? ROI.Size : fallbackSize;
    }

    /// <summary>
    /// Gets a cropped shared <see cref="Mat"/> from <paramref name="src"/> by the <see cref="ROI"/>, but if empty return the <paramref name="src"/> instead
    /// </summary>
    /// <param name="src"></param>
    /// <returns></returns>
    public Mat GetRoiOrDefault(Mat src)
    {
        return src.Roi(ROI, EmptyRoiBehavior.CaptureSource);
    }

    /// <summary>
    /// Gets a cropped shared <see cref="Mat"/> from <paramref name="src"/> by the <see cref="ROI"/>, but if empty crop by <paramref name="fallbackRoi"/>
    /// </summary>
    /// <param name="src"></param>
    /// <param name="fallbackRoi"></param>
    /// <returns></returns>
    public Mat GetRoiOrDefault(Mat src, Rectangle fallbackRoi)
    {
        return HaveROI ? src.Roi(ROI) : src.Roi(fallbackRoi, EmptyRoiBehavior.CaptureSource);
    }

    /// <summary>
    /// Gets a cropped shared <see cref="Mat"/> by the <see cref="ROI"/>, but if empty crop by <see cref="OriginalBoundingRectangle"/>
    /// </summary>
    /// <param name="defaultMat"></param>
    /// <returns></returns>
    public Mat GetRoiOrVolumeBounds(Mat defaultMat)
    {
        return GetRoiOrDefault(defaultMat, OriginalBoundingRectangle);
    }

    /// <summary>
    /// Gets the <see cref="ROI"/>, but if empty returns <see cref="OriginalBoundingRectangle"/>
    /// </summary>
    /// <returns></returns>
    public Rectangle GetRoiOrVolumeBounds()
    {
        return HaveROI ? ROI : OriginalBoundingRectangle;
    }

    /// <summary>
    /// Clears all masks
    /// </summary>
    public void ClearMasks()
    {
        MaskPoints = null;
    }

    /// <summary>
    /// Sets masks only if they are empty
    /// </summary>
    /// <param name="points"></param>
    public void SetMasksIfEmpty(Point[][] points)
    {
        if (HaveMask) return;
        MaskPoints = points;
    }

    /// <summary>
    /// Returns a mask given <see cref="MaskPoints"/>
    /// </summary>
    /// <param name="mat"></param>
    /// <param name="offset"></param>
    /// <returns></returns>
    public Mat? GetMask(Mat mat, Point offset = default)
    {
        return GetMask(MaskPoints, mat, offset);
    }

    public Mat? GetMask(Point[][]? points, Mat mat, Point offset = default)
    {
        if (!HaveMask) return null;

        if (!HaveROI) return mat.CreateMask(points!, offset);
        using var mask = mat.CreateMask(points!, offset);
        return GetRoiOrDefault(mask).Clone();
    }

    /// <summary>
    /// Clones <paramref name="mat"/> to be used as the untouched source of <see cref="ApplyMask(Mat?, Mat)"/>, but only
    /// if there is a mask to apply, otherwise returns null and spare copying the whole layer.
    /// </summary>
    /// <param name="mat">The mat to clone.</param>
    /// <returns>A new mat to dispose, or null if there is no mask.</returns>
    protected Mat? CloneIfMasked(Mat mat)
    {
        return HaveMask ? mat.Clone() : null;
    }

    /// <summary>
    /// Gets the area of <paramref name="target"/> that holds its content plus a <paramref name="padding"/>.
    /// Use it to run operations that only reach a limited distance around the pixels, as the rest of the layer is blank
    /// and the operation would only waste time over it.
    /// </summary>
    /// <param name="target">The mat to get the content area from.</param>
    /// <param name="padding">How far from the content the operation can change pixels, in pixels.</param>
    /// <returns>The area, or <see cref="Rectangle.Empty"/> if <paramref name="target"/> is blank.</returns>
    protected static Rectangle GetContentArea(Mat target, int padding)
    {
        var bounds = CvInvoke.BoundingRectangle(target);
        if (bounds.IsEmpty) return Rectangle.Empty;
        bounds.Inflate(padding, padding);
        bounds.Intersect(new Rectangle(Point.Empty, target.Size));
        return bounds;
    }

    /// <summary>
    /// Gets a shared view of <paramref name="target"/> cropped to its content area, see <see cref="GetContentArea"/>.
    /// </summary>
    /// <param name="target">The mat to crop.</param>
    /// <param name="padding">How far from the content the operation can change pixels, in pixels.</param>
    /// <returns>A mat view to dispose, or null if <paramref name="target"/> is blank.</returns>
    protected static Mat? CropToContent(Mat target, int padding)
    {
        var area = GetContentArea(target, padding);
        return area.IsEmpty ? null : new Mat(target, area);
    }
    /// <summary>
    /// Apply a mask to a mat <paramref name="result"/>
    /// </summary>
    /// <param name="original">Original untouched mat, do nothing if null</param>
    /// <param name="result">Mat to modify and apply the mask</param>
    /// <param name="mask">Mask</param>
    /// <remarks>
    /// The mats and mask can be either the full size or the <see cref="ROI"/> size, the ones with the full size are
    /// cropped by the <see cref="ROI"/> to match the others.
    /// </remarks>
    public void ApplyMask(Mat? original, Mat result, Mat? mask)
    {
        if (original is null || mask is null) return;

        Mat? originalRoi = null;
        Mat? resultRoi = null;
        Mat? maskRoi = null;
        try
        {
            // Bring everything to the same size
            var roiSize = HaveROI ? ROI.Size : result.Size;
            if (original.Size != roiSize) originalRoi = GetRoiOrDefault(original);
            if (result.Size != roiSize) resultRoi = GetRoiOrDefault(result);
            if (mask.Size != roiSize) maskRoi = GetRoiOrDefault(mask);

            var originalMat = originalRoi ?? original;
            var resultMat = resultRoi ?? result;
            var maskMat = maskRoi ?? mask;
            if (originalMat.Size != resultMat.Size || maskMat.Size != resultMat.Size)
            {
                throw new InvalidOperationException(
                    $"Unable to apply the mask, the sizes mismatch: original {originalMat.Size}, result {resultMat.Size}, mask {maskMat.Size}.");
            }

            using var tempMat = originalMat.Clone();
            resultMat.CopyTo(tempMat, maskMat);
            tempMat.CopyTo(resultMat);
        }
        finally
        {
            originalRoi?.Dispose();
            resultRoi?.Dispose();
            maskRoi?.Dispose();
        }
    }

    /// <summary>
    /// Gets a mask and apply it
    /// </summary>
    /// <param name="original">Original unmodified image, do nothing if null</param>
    /// <param name="result">Result image which will also be modified</param>
    public void ApplyMask(Mat? original, Mat result)
    {
        if (original is null || !HaveMask) return;
        using var mask = GetMask(original);
        ApplyMask(original, result, mask);
    }
    /// <summary>
    /// Execute the operation internally, to be override by class
    /// </summary>
    /// <param name="progress"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    protected virtual bool ExecuteInternally(OperationProgress progress)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Execute the operation
    /// </summary>
    /// <param name="progress"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    public bool Execute(OperationProgress? progress = null)
    {
        if (_slicerFile is null)
            throw new InvalidOperationException($"{Title} can't execute due the lacking of a file parent.");
        if (_slicerFile.DecodeType == FileFormat.FileDecodeType.Partial && !CanRunInPartialMode)
            throw new InvalidOperationException(
                $"The file was open in partial mode and the tool \"{Title}\" is unable to run in this mode.\nPlease reload the file in full mode in order to use this tool.");
        if (LayerIndexStart > LayerIndexEnd)
            throw new InvalidOperationException(
                $"{Title} can't execute because the start layer is greater than the end layer.");

        AfterCompleteReport = null;

        if (!IsValidated)
        {
            var msg = Validate();
            if (!string.IsNullOrWhiteSpace(msg))
                throw new InvalidOperationException($"{Title} can't execute due some errors:\n{msg}");
        }

        var ownsProgress = progress is null;
        progress ??= new OperationProgress(CanCancel);
        using var memoryScope = MemoryGovernor.BeginLayerMemoryScope((long)_slicerFile.ResolutionX * _slicerFile.ResolutionY);
        try
        {
            progress.Reset(ProgressAction, LayerRangeCount);
            var result = ExecuteInternally(progress);

            progress.PauseOrCancelIfRequested();
            HaveExecuted = true;
            return result;
        }
        finally
        {
            if (ownsProgress)
            {
                progress.Dispose();
            }
        }
    }

    public Task<bool> ExecuteAsync(OperationProgress? progress = null)
    {
        return Task.Run(() => Execute(progress), progress?.Token ?? default);
    }

    /// <summary>
    /// Execute the operation on a given <see cref="Mat"/>
    /// </summary>
    /// <param name="mat"></param>
    /// <param name="arguments"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    public virtual bool Execute(Mat mat, params object[]? arguments)
    {
        throw new NotImplementedException();
    }

    public Task<bool> ExecuteAsync(Mat mat, params object[]? arguments)
    {
        return Task.Run(() => Execute(mat, arguments));
    }

    /// <summary>
    /// Get the selected layer range in a new array, array index will not match layer index when a range is selected
    /// </summary>
    /// <returns></returns>
    public Layer[] GetSelectedLayerRange()
    {
        return LayerRangeCount == SlicerFile.LayerCount
            ? SlicerFile.AsValueEnumerable().ToArray()
            : SlicerFile.AsValueEnumerable()
                .Where((_, layerIndex) => layerIndex >= LayerIndexStart && layerIndex <= LayerIndexEnd).ToArray();
    }

    /// <summary>
    /// Copy this operation base configuration to another operation.
    /// Layer range, ROI, Masks
    /// </summary>
    /// <param name="operation"></param>
    public void CopyConfigurationTo(Operation operation)
    {
        operation.LayerIndexStart = LayerIndexStart;
        operation.LayerIndexEnd = LayerIndexEnd;
        operation.ROI = ROI;
        operation.MaskPoints = MaskPoints;
    }

    /// <summary>
    /// Serialize class to XML file
    /// </summary>
    /// <param name="path"></param>
    /// <param name="indent"></param>
    public void Serialize(string path, bool indent = false)
    {
        if (indent) XmlExtensions.SerializeToFile(this, path, XmlExtensions.SettingsIndent);
        else XmlExtensions.SerializeToFile(this, path);
    }

    /// <summary>
    /// Gets the file and directory paths stored in the settings, which this operation may read or write.
    /// </summary>
    /// <remarks>Paths can come from untrusted settings files, implementations must not access them.</remarks>
    /// <returns>The paths, entries can be null or empty</returns>
    public virtual IEnumerable<string?> GetReferencedPaths() => [];

    /// <summary>
    /// Clone object
    /// </summary>
    /// <returns></returns>
    public virtual Operation Clone()
    {
        var operation = MemberwiseClone() as Operation;
        operation!.SlicerFile = _slicerFile;
        return operation;
    }

    public override string ToString()
    {
        if (!string.IsNullOrEmpty(ProfileName)) return ProfileName;

        var result = $"{Title}: {LayerRangeString}";
        return result;
    }

    public virtual void Dispose()
    {
        /*GC.SuppressFinalize(this);*/
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!IsValidated ||
            e.PropertyName is nameof(LastValidationMessage) or nameof(IsLastValidationSuccess))
            return;

        IsValidated = false;
        LastValidationMessage = null;
    }

    #endregion

    #region Static Methods

    /// <summary>
    /// Create an instance from a class name or file path
    /// </summary>
    /// <param name="classNamePath">Classname or path to a file</param>
    /// <param name="enableXmlProfileFile">If true, it will attempt to deserialize the operation from a file profile.</param>
    /// <param name="slicerFile"></param>
    /// <returns></returns>
    public static Operation? CreateInstance(string classNamePath, bool enableXmlProfileFile = false,
        FileFormat? slicerFile = null)
    {
        if (string.IsNullOrWhiteSpace(classNamePath)) return null;
        if (enableXmlProfileFile)
        {
            var operation = Deserialize(classNamePath, slicerFile);
            if (operation is not null) return operation;
        }

        var baseName = "Operation";
        if (classNamePath.StartsWith(baseName)) classNamePath = classNamePath[baseName.Length..];
        if (classNamePath == string.Empty) return null;

        var baseType = typeof(Operation).FullName;
        if (string.IsNullOrWhiteSpace(baseType)) return null;
        var classname = baseType + classNamePath + ", UVtools.Core";
        var type = Type.GetType(classname);

        return (slicerFile is null ? type?.CreateInstance() : type?.CreateInstance(slicerFile)) as Operation;
    }

    /// <summary>
    /// Deserialize <see cref="Operation"/> from a XML file
    /// </summary>
    /// <param name="path">XML file path</param>
    /// <param name="slicerFile"></param>
    /// <returns></returns>
    public static Operation? Deserialize(string path, FileFormat? slicerFile = null)
    {
        if (!File.Exists(path)) return null;

        var fileText = File.ReadAllText(path);
        var match = Regex.Match(fileText, @"(?:<\/\s*Operation)([a-zA-Z0-9_]+)(?:\s*>)");
        if (!match.Success) return null;
        if (match.Groups.Count < 1) return null;
        var operationName = match.Groups[1].Value;
        var baseType = typeof(Operation).FullName;
        if (string.IsNullOrWhiteSpace(baseType)) return null;
        var classname = baseType + operationName + ", UVtools.Core";
        var type = Type.GetType(classname);
        if (type is null) return null;

        return Deserialize(path, type, slicerFile);
    }

    /// <summary>
    /// Deserialize <see cref="Operation"/> from a XML file
    /// </summary>
    /// <param name="path">XML file path</param>
    /// <param name="type"></param>
    /// <param name="slicerFile"></param>
    /// <returns></returns>
    public static Operation? Deserialize(string path, Type type, FileFormat? slicerFile = null)
    {
        var serializer = new XmlSerializer(type);
        using var stream = File.OpenRead(path);
        if (serializer.Deserialize(stream) is not Operation operation) return null;

        operation.ImportedFrom = OperationImportFrom.Session;
        if (slicerFile is not null)
        {
            operation.SlicerFile = slicerFile;
            operation.SelectLayers(operation.LayerRangeSelection);
        }

        return operation;
    }

    /// <summary>
    /// Deserialize <see cref="Operation"/> from a XML file
    /// </summary>
    /// <param name="path">XML file path</param>
    /// <param name="operation"></param>
    /// <param name="slicerFile"></param>
    /// <returns></returns>
    public static Operation? Deserialize(string path, Operation operation, FileFormat? slicerFile = null)
    {
        return Deserialize(path, operation.GetType(), slicerFile);
    }

    #endregion
}
