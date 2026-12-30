/*
 *                     GNU AFFERO GENERAL PUBLIC LICENSE
 *                       Version 3, 19 November 2007
 *  Copyright (C) 2007 Free Software Foundation, Inc. <https://fsf.org/>
 *  Everyone is permitted to copy and distribute verbatim copies
 *  of this license document, but changing it is not allowed.
 */

using Emgu.CV;
using CommunityToolkit.Mvvm.ComponentModel;
using Emgu.CV.CvEnum;
using KdTree;
using KdTree.Math;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using EmguExtensions;
using UVtools.Core.Extensions;
using UVtools.Core.FileFormats;
using UVtools.Core.Managers;
using UVtools.Core.MeshFormats;
using UVtools.Core.Voxel;

namespace UVtools.Core.Operations;


#pragma warning disable CS0659 // Type overrides Object.Equals(object o) but does not override Object.GetHashCode()
public sealed partial class OperationLayerExportMesh : Operation
#pragma warning restore CS0659 // Type overrides Object.Equals(object o) but does not override Object.GetHashCode()
{
    #region Enums
    public enum ExportMeshQuality : byte
    {
        Accurate = 1,
        Average = 2,
        Quick = 3,

        Dirty = 6,
        Minecraft = 8
    }


    #endregion

    #region Members

    #endregion

    #region Overrides

    public override bool CanHaveProfiles => false;

    public override string IconClass => "Cube";
    public override string Title => "Export layers to mesh";

    public override string Description =>
        "Reconstructs and export a layer range to a 3D mesh via voxelization.\n" +
        "Note: Depending on quality and triangle count, this will often render heavy files.\n" +
        "This process will not recover your original 3D model as data was already lost when sliced.";

    public override string ConfirmationText =>
        $"generate a mesh from layers {LayerIndexStart} through {LayerIndexEnd}?";

    public override string ProgressTitle =>
        $"Generating a mesh from layers {LayerIndexStart} through {LayerIndexEnd}";

    public override string ProgressAction => "Packed layers";
    public override string? ValidateInternally()
    {
        var sb = new StringBuilder();
        var baseValidation = base.ValidateInternally();
        if (!string.IsNullOrWhiteSpace(baseValidation))
        {
            sb.AppendLine(baseValidation);
        }

        if (MeshFile.FindFileExtension(FilePath) is null)
        {
            sb.AppendLine("The used file extension is invalid.");
        }

        if (!Enum.IsDefined(Quality))
        {
            sb.AppendLine("The selected mesh quality is invalid.");
        }

        if (!Enum.IsDefined(RotateDirection))
        {
            sb.AppendLine("The selected rotation is invalid.");
        }

        if (!Enum.IsDefined(FlipDirection))
        {
            sb.AppendLine("The selected flip direction is invalid.");
        }

        if (!SlicerFile.HaveLayers)
        {
            sb.AppendLine("The file has no layers to export.");
        }
        else if (SlicerFile.BoundingRectangle.IsEmpty)
        {
            sb.AppendLine("The file has no model pixels to export.");
        }

        return sb.ToString();
    }

    /*public override string ToString()
    {
        var result = $"[Crop by ROI: {_cropByRoi}]" +
                     LayerRangeString;
        if (!string.IsNullOrEmpty(ProfileName)) result = $"{ProfileName}: {result}";
        return result;
    }*/

    #endregion

    #region Properties

    [ObservableProperty]
    public partial string FilePath { get; set; } = null!;

    /// <inheritdoc />
    public override IEnumerable<string?> GetReferencedPaths() => [FilePath];

    [ObservableProperty]
    public partial MeshFile.MeshFileFormat MeshFileFormat { get; set; } = MeshFile.MeshFileFormat.BINARY;

    [ObservableProperty]
    public partial ExportMeshQuality Quality { get; set; } = ExportMeshQuality.Accurate;

    [ObservableProperty]
    public partial RotateDirection RotateDirection { get; set; } = RotateDirection.None;

    [ObservableProperty]
    public partial FlipDirection FlipDirection { get; set; } = FlipDirection.None;

    [ObservableProperty]
    public partial bool StripAntiAliasing { get; set; } = true;

    #endregion

    #region Constructor

    public OperationLayerExportMesh() { }

    public OperationLayerExportMesh(FileFormat slicerFile) : base(slicerFile)
    {
        FlipDirection = SlicerFile.DisplayMirror;
    }

    public override void InitWithSlicerFile()
    {
        FilePath = Path.Combine(Path.GetDirectoryName(SlicerFile.FileFullPath) ?? string.Empty, $"{SlicerFile.FilenameNoExt}.{STLMeshFile.FileExtension.Extension}");
    }

    #endregion

    #region Methods

    protected override unsafe bool ExecuteInternally(OperationProgress progress)
    {
        var fileExtension = MeshFile.FindFileExtension(FilePath);
        if (fileExtension is null ||
            !Enum.IsDefined(Quality) ||
            !Enum.IsDefined(RotateDirection) ||
            !Enum.IsDefined(FlipDirection))
        {
            return false;
        }

        //using var meshFile = fileExtension.FileFormatType.CreateInstance<MeshFile>(FilePath, FileMode.Create);
        //new Voxelizer().CreateVoxelMesh(fileExtension.FileFormatType, SlicerFile, FilePath, progress);


        /* Voxelization has 4 overall stages
         * 1.) Generate all visible faces, this is for each pixel we determine which of its faces are visible from outside the model
         * 2.) Collapse faces horizontally, this combines faces that are coplanar horizontally into a longer face, this reduces triangles
         * 3.) Collapse faces that are coplanar and the same size vertically leveraging KD Trees for fast lookups, O(logn) vs O(n) for a normal list
         * 4.) Generate triangles for faces and write out to file
         */

        /* Basic information for the file, how many layers, how big should each voxel be) */
        var qualityScale = (byte)Quality;
        var pixelSize = SlicerFile.PixelSize;
        float xWidth = (pixelSize.Width > 0 ? pixelSize.Width : 0.035f) * qualityScale;
        float yWidth = (pixelSize.Height > 0 ? pixelSize.Height : 0.035f) * qualityScale;
        if (RotateDirection is RotateDirection.Rotate90Clockwise or RotateDirection.Rotate90CounterClockwise)
        {
            (xWidth, yWidth) = (yWidth, xWidth);
        }

        //var totalLayerCount = SlicerFile.LayerCount;
        var distinctLayers = SlicerFile.GetDistinctLayersByPositionZ(LayerIndexStart, LayerIndexEnd).ToArray();
        if (distinctLayers.Length == 0) return false;
        var modelBoundingRectangle = SlicerFile.BoundingRectangle;
        if (modelBoundingRectangle.IsEmpty) return false;

        /* work around the mirror effect, this is caused by the voxel algorithm assuming 0,0 is bottom left, when 0,0 is top left for a Mat
         * ideally we would fix the algorithm itself but that's more invovled. for the time being we'll just flip it verticaly. */
        var workAroundFlip = FlipDirection switch
        {
            FlipDirection.None => FlipDirection.Vertically,
            FlipDirection.Horizontally => FlipDirection.Both,
            FlipDirection.Vertically => FlipDirection.None,
            FlipDirection.Both => FlipDirection.Horizontally,
            _ => throw new NotImplementedException($"Flip type: {FlipDirection} not handled!")
        };

        using var cacheManager = new MatCacheManager(this)
        {
            AutoDispose = true,
            AutoDisposeKeepLast = 1,
            StripAntiAliasing = StripAntiAliasing
        };

        Mat PrepareLayer(uint layerIndex)
        {
            using var mat = SlicerFile.GetMergedMatForSequentialPositionedLayers(layerIndex, cacheManager);
            using var matRoi = mat.Roi(modelBoundingRectangle);
            var prepared = matRoi.Clone();

            try
            {
                if (workAroundFlip != FlipDirection.None)
                {
                    CvInvoke.Flip(prepared, prepared, (FlipType)workAroundFlip);
                }

                if (RotateDirection != RotateDirection.None)
                {
                    CvInvoke.Rotate(prepared, prepared, (RotateFlags)RotateDirection);
                }
            }
            catch
            {
                prepared.Dispose();
                throw;
            }

            if (qualityScale <= 1)
            {
                return prepared;
            }

            var resized = new Mat();
            try
            {
                CvInvoke.Resize(prepared, resized, Size.Empty, 1.0 / qualityScale, 1.0 / qualityScale, Inter.Area);
                return resized;
            }
            catch
            {
                resized.Dispose();
                throw;
            }
            finally
            {
                prepared.Dispose();
            }
        }

        /*const float threshold = 0.5f;

        int x_res = SlicerFile.BoundingRectangle.Width;
        int y_res = SlicerFile.BoundingRectangle.Height;
        int z_res = (int)LayerRangeCount;
        float x_grid_min = -(x_res / 2.0f);
        float x_grid_max = x_res / 2.0f;
        float y_grid_min = -(y_res / 2.0f);
        float y_grid_max = y_res / 2.0f;
        float z_grid_min = -(z_res / 2.0f);
        float z_grid_max = z_res / 2.0f;

        var triangles = new List<Vector3>();
        float[] xyplane0 = new float[x_res * y_res];
        float[] xyplane1 = new float[x_res * y_res];


        for (uint layerIndex = LayerIndexStart; layerIndex <= LayerIndexEnd; layerIndex++)
        {
            using var matRoi = SlicerFile[layerIndex].LayerMatModelBoundingRectangle;
            using var mat = new Mat();
            matRoi.RoiMat.ConvertTo(mat, DepthType.Cv32F, 1.0 / 255);

            if (layerIndex == LayerIndexStart)
            {
                xyplane0 = mat.GetDataSpan<float>().ToArray();
                continue;
            }

            xyplane1 = mat.GetDataSpan<float>().ToArray();

            // Calculate triangles for the xy-planes corresponding to z - 1 and z by marching cubes.
            MarchingCubes.TesselateAdjacentXyPlanePair(
                xyplane0, xyplane1,
                (int)(layerIndex - LayerIndexStart - 1),
                triangles,
                threshold, // Use threshold as isovalue.
                x_grid_min, x_grid_max, x_res,
                y_grid_min, y_grid_max, y_res,
                z_grid_min, z_grid_max, z_res);

            (xyplane0, xyplane1) = (xyplane1, xyplane0);

            progress++;
        }

        return true;*/

        /* For the 1st stage, we maintain up to 3 mats, the current layer, the one below us, and the one above us
         * (below will be null when current layer is 0, above will be null when currentlayer is layercount-1) */
        /* We init the aboveLayer to the first layer, in the loop coming up we shift above->current->below, so this effectively inits current layer */
        Mat? aboveLayer = PrepareLayer(distinctLayers[0].Index);

        Mat? curLayer = null;
        Mat? belowLayer = null;

        /* List of faces to process, great for debugging if you are haveing issues with a face of particular orientation. */
        var facesToCheck = new[] { Voxelizer.FaceOrientation.Front, Voxelizer.FaceOrientation.Back, Voxelizer.FaceOrientation.Left, Voxelizer.FaceOrientation.Right, Voxelizer.FaceOrientation.Top, Voxelizer.FaceOrientation.Bottom };

        /* Init of other objects that will be used in subsequent stages */
        var rootFaces = new Voxelizer.UVFace?[distinctLayers.Length];
        var layerTrees = new KdTree<float, Voxelizer.UVFace>[distinctLayers.Length];

        progress.Reset("layers", (uint)distinctLayers.Length);
        progress.Title = "Stage 1: Generating faces from layers";
        //progress.ItemCount = LayerRangeCount;

        /* Begin Stage 1, identifying all faces that are visible from outside the model */
        try
        {
            for (uint layerIndex = 0; layerIndex < distinctLayers.Length; layerIndex++)
            {
            Voxelizer.UVFace? currentFaceItem = null;

            /* Should contain a list of all found faces on this layer, keyed by the face orientation */
            var foundFaces = new Dictionary<Voxelizer.FaceOrientation, List<Point>>();

            /* move current layer to below */
            belowLayer = curLayer;

            /* move above layer to us */
            curLayer = aboveLayer;

            /* bring in a new aboveLayer if we need to */
            if (layerIndex < distinctLayers.Length - 1)
            {
                aboveLayer = PrepareLayer(distinctLayers[(int)layerIndex+1].Index);
            }
            else
            {
                aboveLayer = null;
            }

            /* get image of pixels to do neighbor checks on */
            using var voxelLayer = Voxelizer.BuildVoxelLayerImage(curLayer!, aboveLayer, belowLayer);
            var voxelSpan = voxelLayer.BytePointer;

            /* Seems to be faster to parallel on the Y and not the X */
            Parallel.For(0, curLayer!.Height, CoreSettings.GetParallelOptions(progress), y =>
            {
                progress.PauseIfRequested();
                /* Collects all the faces found for this thread, will be combined into the main dictionary later */
                Dictionary<Voxelizer.FaceOrientation, List<Point>>? threadDict = null;
                var width = curLayer.Width;
                var row = new ReadOnlySpan<byte>(voxelSpan + voxelLayer.GetPixelPos(0, y), width);
                var searchFrom = 0;
                while (searchFrom < width)
                {
                    /* Jump over the empty pixels, most of the layer is empty */
                    var next = row[searchFrom..].IndexOfAnyExcept((byte)0);
                    if (next < 0) break;
                    var x = searchFrom + next;
                    searchFrom = x + 1;

                    var faces = Voxelizer.GetOpenFaces(curLayer, x, y, belowLayer, aboveLayer);
                    if (faces == Voxelizer.FaceOrientation.None) continue;
                    threadDict ??= new Dictionary<Voxelizer.FaceOrientation, List<Point>>();
                    foreach (var face in facesToCheck)
                    {
                        if (!faces.HasFlag(face)) continue;
                        if (!threadDict.ContainsKey(face)) threadDict.Add(face, []);
                        threadDict[face].Add(new Point(x, y));
                    }
                }

                if (threadDict is null) return; // Nothing found on this row

                /* merge all found faces to main foundFaces dictionary */
                lock (foundFaces)
                {
                    foreach (var kvp in threadDict)
                    {
                        if (!foundFaces.ContainsKey(kvp.Key)) foundFaces.Add(kvp.Key, []);
                        lock (foundFaces[kvp.Key]) foundFaces[kvp.Key].AddRange(kvp.Value);
                    }
                }
            });

            /* Begin stage 2, horizontal combining of coplanar faces */
            foreach (var faceType in facesToCheck)
            {
                if (foundFaces.ContainsKey(faceType) == false || foundFaces[faceType].Count == 0) continue;

                if (faceType
                    is Voxelizer.FaceOrientation.Front
                    or Voxelizer.FaceOrientation.Back
                    or Voxelizer.FaceOrientation.Top
                    or Voxelizer.FaceOrientation.Bottom)
                {
                    /* sort the faces by coordinate */
                    foundFaces[faceType] = foundFaces[faceType].OrderBy(f => f.Y).ThenBy(f => f.X).ToList();

                    var startX = foundFaces[faceType][0].X;
                    var curX = foundFaces[faceType][0].X;
                    var startY = foundFaces[faceType][0].Y;
                    var curY = foundFaces[faceType][0].Y;

                    foreach (var f in foundFaces[faceType].Skip(1))
                    {
                        if (f.Y == curY)
                        {
                            /* same row...*/
                            if (f.X == curX + 1)
                            {
                                /* this face is adjecent to the previous, just increase the "width" */
                                curX++;
                            }
                            else
                            {
                                /* This face is disconnected by at least 1 pixel from the chain we've been building */
                                /* Create a UVFace for the current chain and reset to this one */
                                if (currentFaceItem is null)
                                {
                                    rootFaces[layerIndex] = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight};
                                    currentFaceItem = rootFaces[layerIndex];
                                }
                                else
                                {
                                    currentFaceItem.FlatListNext = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                    currentFaceItem = currentFaceItem.FlatListNext;
                                }
                                //faceTree.Add(new float[] { (float)faceType, startX, startY, layerIndex }, new UVFace() { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1) });
                                /* disconnected */
                                startX = f.X;
                                curX = f.X;

                            }
                        }
                        else
                        {
                            /* this face isn't on the same Y row as previous, therefore it is disconnected. */
                            /* Create a UVFace for the current chain and reset to this one */
                            if (currentFaceItem is null)
                            {
                                rootFaces[layerIndex] = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                currentFaceItem = rootFaces[layerIndex];
                            }
                            else
                            {
                                currentFaceItem.FlatListNext = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                currentFaceItem = currentFaceItem.FlatListNext;
                            }
                            startY = f.Y;
                            curY = f.Y;
                            startX = f.X;
                            curX = f.X;
                        }
                    }
                    /* we've gone through all the faces, add the final chain we've been building */
                    /* Create a UVFace for the final chain */
                    if (currentFaceItem is null)
                    {
                        rootFaces[layerIndex] = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                        currentFaceItem = rootFaces[layerIndex];
                    }
                    else
                    {
                        currentFaceItem.FlatListNext = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curX - startX + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                        currentFaceItem = currentFaceItem.FlatListNext;
                    }
                }

                if (faceType is Voxelizer.FaceOrientation.Left or Voxelizer.FaceOrientation.Right)
                {
                    /* sort the faces by coordinate */
                    foundFaces[faceType] = foundFaces[faceType].OrderBy(f => f.X).ThenBy(f => f.Y).ToList();

                    var startX = foundFaces[faceType][0].X;
                    var curX = foundFaces[faceType][0].X;
                    var startY = foundFaces[faceType][0].Y;
                    var curY = foundFaces[faceType][0].Y;
                    foreach (var f in foundFaces[faceType].Skip(1))
                    {
                        if (f.X == curX)
                        {
                            /* same column...*/
                            if (f.Y == curY + 1)
                            {
                                /* this face is adjecent to the previous, just increase the "width" */
                                curY++;
                            }
                            else
                            {
                                /* This face is disconnected by at least 1 pixel from the chain we've been building */
                                /* Create a UVFace for the current chain and reset to this one */
                                if (currentFaceItem is null)
                                {
                                    rootFaces[layerIndex] = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curY - startY + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                    currentFaceItem = rootFaces[layerIndex];
                                }
                                else
                                {
                                    currentFaceItem.FlatListNext = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curY - startY + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                    currentFaceItem = currentFaceItem.FlatListNext;
                                }
                                startY = f.Y;
                                curY = f.Y;
                            }
                        }
                        else
                        {
                            /* this face is on a different column, cannot be part of the current chain we're building */
                            /* Create a UVFace for the current chain and reset to this one */
                            if (currentFaceItem is null)
                            {
                                rootFaces[layerIndex] = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curY - startY + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                currentFaceItem = rootFaces[layerIndex];
                            }
                            else
                            {
                                currentFaceItem.FlatListNext = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curY - startY + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                                currentFaceItem = currentFaceItem.FlatListNext;
                            }
                            startY = f.Y;
                            curY = f.Y;
                            startX = f.X;
                            curX = f.X;
                        }
                    }
                    if (currentFaceItem is null)
                    {
                        rootFaces[layerIndex] = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curY - startY + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                        currentFaceItem = rootFaces[layerIndex];
                    }
                    else
                    {
                        currentFaceItem.FlatListNext = new Voxelizer.UVFace { LayerIndex = layerIndex, Type = faceType, FaceRect = new Rectangle(startX, startY, curY - startY + 1, 1), LayerHeight = distinctLayers[(int)layerIndex].LayerHeight };
                        currentFaceItem = currentFaceItem.FlatListNext;
                    }
                }
            }

            belowLayer?.Dispose();
            belowLayer = null;

            progress++;

                if (progress.Token.IsCancellationRequested)
                {
                    return false;
                }

            }
        }
        finally
        {
            belowLayer?.Dispose();
            curLayer?.Dispose();
            aboveLayer?.Dispose();
        }

        if (!rootFaces.Any(static face => face is not null))
        {
            return false;
        }

        progress.Title = "Stage 2: Building KD Trees";
        progress.ProcessedItems = 0;

        /* We build out a 3 dimensional KD tree for each layer, having 1 big KD tree is prohibitive when you get to millions and millions of faces. */
        Parallel.For(0, distinctLayers.Length, CoreSettings.GetParallelOptions(progress), layerIndex =>
        {
            progress.PauseIfRequested();
            /* Create the KD tree for the layer, in practice there should never be dups, but just in case, set to skip */
            layerTrees[layerIndex] = new KdTree<float, Voxelizer.UVFace>(3, new FloatMath(), AddDuplicateBehavior.Skip);

            /* Walk the linked list of UVFaces, adding them to the tree */
            var currentFaceItem = rootFaces[layerIndex];
            if (currentFaceItem is null)
            {
                progress.LockAndIncrement();
                return;
            }
            while (currentFaceItem.FlatListNext is not null)
            {
                layerTrees[layerIndex].Add([(float)currentFaceItem.Type, currentFaceItem.FaceRect.X, currentFaceItem.FaceRect.Y
                ], currentFaceItem);
                currentFaceItem = currentFaceItem.FlatListNext;
            }
            layerTrees[layerIndex].Add([(float)currentFaceItem.Type, currentFaceItem.FaceRect.X, currentFaceItem.FaceRect.Y
            ], currentFaceItem);

            progress.LockAndIncrement();
        });

        if (progress.Token.IsCancellationRequested)
        {
            return false;
        }

        progress.Title = "Stage 3: Collapsing faces";
        progress.ProcessedItems = 0;
        /* Begin Stage 3: Vertical collapse
         * Since we don't modify the lists/objects and only connect them via doubly linked list
         * we can process each layer independant of the others.
         */
        Parallel.For(0, distinctLayers.Length, CoreSettings.GetParallelOptions(progress), i =>
        {
            progress.PauseIfRequested();
            /* if no faces on this layer... skip.... needed for empty layers */
            if (layerTrees[i] is null)
            {
                progress.LockAndIncrement();
                return;
            }

            /* check each point in the current layers tree */
            foreach (var point in layerTrees[i])
            {
                /* if this point already has a parent, skip */
                if (point.Value.Parent is not null) continue;


                /* deterimine the point below to check.
                 * For front/back/left/right its the same X/Y point and Z is different, and Z is done basically by looking at the layer tree below us
                 * For Top/Bottom its a bit different, the Z stays the same (we query our own layer tree) but the Y coordinate is 1 less */

                float[]? pointBelow = null;
                KdTree<float, Voxelizer.UVFace>? treeBelow = null;
                if (point.Value.Type is Voxelizer.FaceOrientation.Top or Voxelizer.FaceOrientation.Bottom)
                {
                    if (point.Value.Type == Voxelizer.FaceOrientation.Top)
                    {
                        pointBelow = [point.Point[0], point.Point[1], point.Point[2] - 1];
                    }
                    else
                    {
                        pointBelow = [point.Point[0], point.Point[1], point.Point[2] - 1];
                    }
                    treeBelow = layerTrees[i];
                }
                else
                {
                    pointBelow = [point.Point[0], point.Point[1], point.Point[2]];
                    if (i > 0)
                    {
                        treeBelow = layerTrees[i - 1];
                    }
                }

                var faceBelow = treeBelow?.FindValueAt(pointBelow);
                if (faceBelow is null) continue;
                /* if we find a face below us it has to be the same width too */
                if (point.Value.FaceRect.Width == faceBelow.FaceRect.Width)
                {
                    /* same coordinate, same width, safe to merge together. Do so by doubly linking the items */
                    point.Value.Parent = faceBelow;
                    faceBelow.Child = point.Value;
                }
            }
            progress.LockAndIncrement();
        });

        if (progress.Token.IsCancellationRequested)
        {
            return false;
        }

        progress.Title = "Stage 4: Writing the file";
        progress.ProcessedItems = 0;

        var tmpFile = PathExtensions.GetTemporaryFilePathWithExtension(fileExtension.Extension, $"UVtools{Id}-");
        try
        {
            using (var mesh = fileExtension.FileFormatType.CreateInstance<MeshFile>(tmpFile, FileMode.Create, MeshFileFormat, SlicerFile)
                              ?? throw new InvalidOperationException($"Unable to create mesh exporter for '.{fileExtension.Extension}'."))
            {
                mesh.BeginWrite();

                /* Begin Stage 4, generating triangles and saving to file */
                for (var treeIndex = 0; treeIndex < layerTrees.Length; treeIndex++)
                {
                    var tree = layerTrees[treeIndex];
                    if (tree is not null)
                    {
                        var layer = distinctLayers[treeIndex];
                        var bottomPositionZ = MathF.Max(0, layer.PositionZ - layer.LayerHeight);

                        /* only process UVFaces that do not have a parent, these are the "root" faces that couldn't be combined with something above them */
                        foreach (var p in tree.Where(p => p.Value.Parent is null))
                        {
                            /* generate the triangles */
                            foreach (var f in Voxelizer.MakeFacetsForUVFace(p.Value, xWidth, yWidth, bottomPositionZ))
                            {
                                /* write to file */
                                mesh.WriteTriangle(f.p1, f.p2, f.p3, f.normal);
                            }
                        }
                    }

                    if (progress.Token.IsCancellationRequested)
                    {
                        return false;
                    }

                    progress++;
                }
                mesh.EndWrite();
            }

            if (progress.Token.IsCancellationRequested || !File.Exists(tmpFile)) return false;
            File.Move(tmpFile, FilePath, true);

            return true;
        }
        finally
        {
            if (File.Exists(tmpFile))
            {
                File.Delete(tmpFile);
            }
        }
    }


    #endregion

    #region Equality

    private bool Equals(OperationLayerExportMesh other)
    {
        return FilePath == other.FilePath && MeshFileFormat == other.MeshFileFormat && Quality == other.Quality && RotateDirection == other.RotateDirection && FlipDirection == other.FlipDirection && StripAntiAliasing == other.StripAntiAliasing;
    }

    public override bool Equals(object? obj)
    {
        return ReferenceEquals(this, obj) || obj is OperationLayerExportMesh other && Equals(other);
    }


    #endregion
}
