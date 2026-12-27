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
using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using UVtools.Core.Gerber;
using Xunit;

namespace UVtools.Tests;

public class GerberFormatTests
{
    private static Mat DrawPlate(string gerber, SizeF offsetMm)
    {
        using var file = new TempFile(gerber);
        var mat = new Mat(PcbFixtures.PlatePixels, PcbFixtures.PlatePixels, DepthType.Cv8U, 1);
        mat.SetTo(new MCvScalar(0));
        GerberFormat.ParseAndDraw(file.Path, mat, new SizeF(PcbFixtures.Ppmm, PcbFixtures.Ppmm), offset: offsetMm);
        return mat;
    }

    [Fact]
    public void NegativeCoordinatesKeepTheirSign()
    {
        // Y -20..-40 shifted up by 50mm lands at 10..30mm, ie 100..300px.
        // Dropping the sign would draw it at 70..90mm instead.
        using var mat = DrawPlate(PcbFixtures.NegativeYBoard, new SizeF(0, 50));

        var rectangle = CvInvoke.BoundingRectangle(mat);
        Assert.Equal(100, rectangle.X);
        Assert.Equal(100, rectangle.Y);
    }

    [Fact]
    public void PositiveCoordinatesAreUnaffected()
    {
        using var mat = DrawPlate(PcbFixtures.PositiveYBoard, SizeF.Empty);

        var rectangle = CvInvoke.BoundingRectangle(mat);
        Assert.Equal(100, rectangle.X);
        Assert.Equal(200, rectangle.Y);
    }

    [Fact]
    public void NegativeCoordinatesFallOffTheCanvasWithoutAnOffset()
    {
        // Correctly signed, the board sits at a negative pixel row and OpenCV clips all of it away.
        // Before the sign was honoured this drew the board as if it were at positive Y.
        using var mat = DrawPlate(PcbFixtures.NegativeYBoard, SizeF.Empty);

        Assert.Equal(0, CvInvoke.CountNonZero(mat));
    }

    [Fact]
    public void BoundsReportTheDeclaredCoordinates()
    {
        using var file = new TempFile(PcbFixtures.NegativeYBoard);
        using var mat = new Mat(1, 1, DepthType.Cv8U, 1);

        var document = GerberFormat.ParseAndDraw(file.Path, mat, new SizeF(PcbFixtures.Ppmm, PcbFixtures.Ppmm));

        Assert.NotNull(document.BoundsMm);
        var bounds = document.BoundsMm.Value;
        Assert.Equal(10, bounds.Left, 3);
        Assert.Equal(30, bounds.Right, 3);
        Assert.Equal(-40, bounds.Top, 3);
        Assert.Equal(-20, bounds.Bottom, 3);
    }

    [Fact]
    public void BoundsAreNullWhenNothingIsPlotted()
    {
        using var file = new TempFile("%FSLAX46Y46*%\n%MOMM*%\nM02*\n");
        using var mat = new Mat(1, 1, DepthType.Cv8U, 1);

        var document = GerberFormat.ParseAndDraw(file.Path, mat, new SizeF(PcbFixtures.Ppmm, PcbFixtures.Ppmm));

        Assert.Null(document.BoundsMm);
    }

    [Fact]
    public void RectangleApertureFlashesAtNegativeCoordinates()
    {
        // The corner of a rectangle aperture is derived from the flash centre. Clamping that corner to
        // zero would move this pad to the origin instead of leaving it on the board.
        var offset = new SizeF(0, 50);
        using var mat = DrawPlate(PcbFixtures.NegativeYBoardWithPads, offset);

        var square = PcbFixtures.CountAt(mat, new PointF(20, -30), offset, flipY: false);
        var circle = PcbFixtures.CountAt(mat, new PointF(15, -25), offset, flipY: false);

        Assert.Equal(64, circle);   // control: a circle aperture at the same kind of coordinate
        Assert.Equal(64, square);
    }

    [Fact]
    public void AttributeValuesAreNotParsedAsCoordinates()
    {
        // #1159: the net names TX0 and Y1 read as X0 and Y1, which drew a track from the end of the real one
        using var mat = DrawPlate(
            """
            %FSLAX46Y46*%
            %MOMM*%
            %LPD*%
            G01*
            %ADD26C,0.800000*%
            D26*
            X50000000Y20000000D02*
            X50000000Y40000000D01*
            %TO.N,/TX0*%
            %TO.C,Y1*%
            M02*
            """, SizeF.Empty);

        var rectangle = CvInvoke.BoundingRectangle(mat);
        Assert.InRange(rectangle.X, 490, 500);
        Assert.InRange(rectangle.Y, 190, 200);
        Assert.InRange(rectangle.Right, 500, 510);
        Assert.InRange(rectangle.Bottom, 400, 410);
    }

    [Fact]
    public void AttributeValuesDoNotChangeTheAperture()
    {
        // #1159: the component name D12 read as selecting the undefined aperture 12, dropping the next pad
        using var mat = DrawPlate(
            """
            %FSLAX46Y46*%
            %MOMM*%
            %ADD10C,2.000000*%
            D10*
            X20000000Y20000000D03*
            %TO.C,D12*%
            X40000000Y20000000D03*
            %TD*%
            M02*
            """, SizeF.Empty);

        Assert.Equal(64, PcbFixtures.CountAt(mat, new PointF(20, 20), SizeF.Empty, flipY: false));
        Assert.Equal(64, PcbFixtures.CountAt(mat, new PointF(40, 20), SizeF.Empty, flipY: false));
    }

    private const string MillimeterHeader = "%FSLAX46Y46*%\n%MOMM*%\n";

    private static Mat DrawNonSquarePlate(string commands, float ppmmX, float ppmmY,
        bool antiAlias = false, double sizeScale = 1)
    {
        using var file = new TempFile(MillimeterHeader + commands + "\nM02*\n");
        var mat = new Mat(600, 600, DepthType.Cv8U, 1);
        mat.SetTo(new MCvScalar(0));
        var document = new GerberFormat { XYppmm = new SizeF(ppmmX, ppmmY), SizeScale = sizeScale };
        GerberFormat.ParseAndDraw(document, file.Path, mat, antiAlias);
        return mat;
    }

    [Theory]
    [InlineData(60, 40, false)]
    [InlineData(40, 60, false)]
    [InlineData(60, 40, true)]
    [InlineData(59.52f, 40.32f, false)]
    public void TracksKeepPhysicalWidthOnBothAxes(float ppmmX, float ppmmY, bool antiAlias)
    {
        using var horizontal = DrawNonSquarePlate(
            "%ADD10C,0.3*%\nD10*\nX2000000Y2000000D02*\nX6000000Y2000000D01*", ppmmX, ppmmY, antiAlias);
        using var vertical = DrawNonSquarePlate(
            "%ADD10C,0.3*%\nD10*\nX2000000Y2000000D02*\nX2000000Y6000000D01*", ppmmX, ppmmY, antiAlias);

        // Raster edges include their boundary pixels; AA adds at most a fringe pixel on either side.
        Assert.InRange(CvInvoke.BoundingRectangle(horizontal).Height, 0.3 * ppmmY, 0.3 * ppmmY + 3);
        Assert.InRange(CvInvoke.BoundingRectangle(vertical).Width, 0.3 * ppmmX, 0.3 * ppmmX + 3);
        Assert.Equal(255, PixelAt(horizontal, (int)(2 * ppmmX - 0.1 * ppmmX), (int)(2 * ppmmY)));
        Assert.Equal(0, PixelAt(horizontal, (int)(2 * ppmmX - 0.25 * ppmmX), (int)(2 * ppmmY)));
    }

    [Theory]
    [InlineData(60, 40)]
    [InlineData(40, 60)]
    public void AdjacentHorizontalTracksKeepTheirGap(float ppmmX, float ppmmY)
    {
        using var mat = DrawNonSquarePlate(
            "%ADD10C,0.3*%\nD10*\nX2000000Y2000000D02*\nX6000000Y2000000D01*\n" +
            "X2000000Y2500000D02*\nX6000000Y2500000D01*", ppmmX, ppmmY);

        Assert.Equal(255, PixelAt(mat, (int)(4 * ppmmX), (int)(2 * ppmmY)));
        Assert.Equal(0, PixelAt(mat, (int)(4 * ppmmX), (int)(2.25 * ppmmY)));
        Assert.Equal(255, PixelAt(mat, (int)(4 * ppmmX), (int)(2.5 * ppmmY)));
    }

    [Theory]
    [InlineData("G02")]
    [InlineData("G03")]
    public void CircularTracksKeepWidthAtBothTangents(string interpolation)
    {
        using var mat = DrawNonSquarePlate(
            $"%ADD10C,0.3*%\nD10*\nG75*\nX6000000Y4000000D02*\n{interpolation}X6000000Y4000000I-2000000J0D01*", 60, 40);

        // Full circle centered at (4,4), radius 2mm, with a 0.15mm aperture radius.
        Assert.Equal(255, PixelAt(mat, 360, 160));
        Assert.Equal(255, PixelAt(mat, 240, 240));
        Assert.Equal(0, PixelAt(mat, 240, 249));
        Assert.Equal(0, PixelAt(mat, 373, 160));
    }

    [Theory]
    [InlineData(0, 60, 40)]
    [InlineData(90, 60, 40)]
    [InlineData(90, 40, 60)]
    public void MacroVectorLinesKeepWidthAndSquareEnds(int rotation, float ppmmX, float ppmmY)
    {
        using var mat = DrawNonSquarePlate(
            $"%AMTRACK*20,1,0.3,-1,0,1,0,{rotation}*%\n%ADD10TRACK*%\nD10*\nX4000000Y4000000D03*", ppmmX, ppmmY);

        var bounds = CvInvoke.BoundingRectangle(mat);
        Assert.InRange(rotation == 0 ? bounds.Height : bounds.Width,
            0.3 * (rotation == 0 ? ppmmY : ppmmX), 0.3 * (rotation == 0 ? ppmmY : ppmmX) + 1);
        Assert.InRange(rotation == 0 ? bounds.Width : bounds.Height,
            2 * (rotation == 0 ? ppmmX : ppmmY), 2 * (rotation == 0 ? ppmmX : ppmmY) + 1);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void DiagonalTracksScaleTheirPhysicalWidth(double sizeScale)
    {
        using var mat = DrawNonSquarePlate(
            "%ADD10C,0.3*%\nD10*\nX2000000Y2000000D02*\nX6000000Y6000000D01*", 60, 40,
            sizeScale: sizeScale);

        // Perpendicular samples at distances 0.11mm and 0.25mm from the diagonal's center.
        Assert.Equal(255, PixelAt(mat, (int)Math.Round((4 + 0.08 * sizeScale) * 60),
            (int)Math.Round((4 - 0.08 * sizeScale) * 40)));
        Assert.Equal(0, PixelAt(mat, (int)Math.Round((4 + 0.18 * sizeScale) * 60),
            (int)Math.Round((4 - 0.18 * sizeScale) * 40)));
    }

    [Theory]
    [InlineData("X6000000Y2000000D01*", 60, 40, 4.4, 0.2)]
    [InlineData("X2000000Y6000000D01*", 60, 40, 0.4, 4.2)]
    [InlineData("X6000000Y6000000D01*", 60, 40, 4.4, 4.2)]
    [InlineData("X6000000Y6000000D01*", 50, 50, 4.4, 4.2)]
    public void RectangleApertureTracksAreDrawn(string track, float ppmmX, float ppmmY, double width, double height)
    {
        using var mat = DrawNonSquarePlate(
            $"%ADD10R,0.4X0.2*%\nD10*\nX2000000Y2000000D02*\n{track}", ppmmX, ppmmY);

        var bounds = CvInvoke.BoundingRectangle(mat);
        Assert.InRange(bounds.Width, width * ppmmX - 1, width * ppmmX + 1);
        Assert.InRange(bounds.Height, height * ppmmY - 1, height * ppmmY + 1);
    }

    [Theory]
    [InlineData("X2000000Y2000000D02*\nX6000000Y6000000D01*", 1)]
    [InlineData("X2000000Y6000000D02*\nX6000000Y2000000D01*", -1)]
    public void DiagonalRectangleTracksSweepTheCorners(string track, int slope)
    {
        using var mat = DrawNonSquarePlate($"%ADD10R,0.4X0.2*%\nD10*\n{track}", 50, 50);

        // The swept area reaches (0.4 + 0.2) / 2 = 0.3 mm above and below the center of a 45 degree track
        Assert.Equal(255, PixelAt(mat, 200, 200));
        Assert.Equal(255, PixelAt(mat, 200, 200 - 13 * slope));
        Assert.Equal(255, PixelAt(mat, 200, 200 + 13 * slope));
        Assert.Equal(0, PixelAt(mat, 200, 200 - 18 * slope));
        Assert.Equal(0, PixelAt(mat, 200, 200 + 18 * slope));
    }

    [Fact]
    public void ClearStrokeErasesTheSameNonSquareFootprint()
    {
        const string stroke = "X2000000Y2000000D02*\nX6000000Y6000000D01*\n";
        using var mat = DrawNonSquarePlate(
            "%ADD10C,0.3*%\nD10*\n" + stroke + "%LPC*%\n" + stroke, 60, 40);

        Assert.Equal(0, CvInvoke.CountNonZero(mat));
    }

    private static byte PixelAt(Mat mat, int x, int y) => mat.GetRawData(y, x)[0];

    private static (Mat Mat, GerberFormat Document) DrawDocument(string gerber, double sizeScale = 1)
    {
        using var file = new TempFile(gerber);
        var mat = new Mat(PcbFixtures.PlatePixels, PcbFixtures.PlatePixels, DepthType.Cv8U, 1);
        mat.SetTo(new MCvScalar(0));
        var document = new GerberFormat
        {
            XYppmm = new SizeF(PcbFixtures.Ppmm, PcbFixtures.Ppmm),
            SizeScale = sizeScale
        };
        GerberFormat.ParseAndDraw(document, file.Path, mat);
        return (mat, document);
    }

    [Fact]
    public void ArcExactToTheFileResolutionIsDrawn()
    {
        // 2.4 inch: the end point of this 0.254mm radius arc is rounded by about 1µm, less than one coordinate step,
        // which was rejected for differing by more than 0.1% of the radius
        using var mat = DrawPlate(
            """
            %FSLAX24Y24*%
            %MOIN*%
            %ADD10C,0.004*%
            D10*
            G75*
            X10100Y10000D02*
            G03X10071Y10071I-100J0D01*
            M02*
            """, SizeF.Empty);

        // The middle of the arc, at 22.5°
        Assert.Equal(255, PixelAt(mat, (int)Math.Round(1.00924 * 254), (int)Math.Round(1.00383 * 254)));
    }

    [Fact]
    public void UnresolvableArcStillMovesToItsEndPoint()
    {
        // The end point is 9mm from the center but the start is 1mm away: drawn as a straight segment, and the next
        // line starts where the arc ends instead of where it started
        using var mat = DrawPlate(MillimeterHeader +
            """
            %ADD10C,0.4*%
            D10*
            G75*
            X10000000Y10000000D02*
            G03X20000000Y10000000I1000000J0D01*
            G01X20000000Y30000000D01*
            M02*
            """, SizeF.Empty);

        Assert.Equal(255, PixelAt(mat, 150, 100)); // the straight segment
        Assert.Equal(255, PixelAt(mat, 200, 200)); // the line from the arc end point
        Assert.Equal(0, PixelAt(mat, 150, 200));   // a line from the arc start point would pass here
    }

    [Theory]
    // Center line 2x0.4 at (1,0), rotated to (0,1)
    [InlineData("21,1,2,0.4,1,0,90", 200, 210, 200, 190)]
    // Vector line (0,0)->(2,0), rotated to (0,0)->(0,2)
    [InlineData("20,1,0.2,0,0,2,0,90", 200, 215, 200, 185)]
    // Outline triangle (0,0),(2,0),(2,1), rotated to (0,0),(0,2),(-1,2)
    [InlineData("4,1,3,0,0,2,0,2,1,0,0,90", 197, 213, 203, 187)]
    // Triangle polygon with a vertex on +X, rotated to +Y
    [InlineData("5,1,3,0,0,2,90", 200, 208, 200, 192)]
    // Center line 4x0.4 at the origin rotated 30°, which isn't a multiple of 90°
    [InlineData("21,1,4,0.4,0,0,30", 217, 210, 217, 190)]
    public void MacroPrimitivesRotateCounterclockwise(string primitive, int litX, int litY, int darkX, int darkY)
    {
        using var mat = DrawPlate(MillimeterHeader +
            $"%AMROT*{primitive}*%\n%ADD11ROT*%\nD11*\nX20000000Y20000000D03*\nM02*\n", SizeF.Empty);

        Assert.Equal(255, PixelAt(mat, litX, litY));
        Assert.Equal(0, PixelAt(mat, darkX, darkY));
    }

    [Fact]
    public void DefiningAnApertureDoesNotSelectIt()
    {
        // D11 is defined between the move and the draw, the line must still use D10
        using var mat = DrawPlate(MillimeterHeader +
            """
            %ADD10C,0.2*%
            D10*
            X10000000Y10000000D02*
            %ADD11C,2*%
            X30000000Y10000000D01*
            M02*
            """, SizeF.Empty);

        Assert.InRange(CvInvoke.BoundingRectangle(mat).Height, 1, 4);
    }

    [Theory]
    // A 2mm pad is 20 pixels, it was one pixel larger on each axis
    [InlineData(1, 190, 20)]
    // Scaled, it grew to the right and down only
    [InlineData(1.5, 185, 30)]
    public void RectangleHasItsSizeAndStaysCentered(double sizeScale, int expectedStart, int expectedSize)
    {
        var (mat, _) = DrawDocument(MillimeterHeader + "%ADD10R,2X2*%\nD10*\nX20000000Y20000000D03*\nM02*\n", sizeScale);
        using (mat)
        {
            var rectangle = CvInvoke.BoundingRectangle(mat);
            Assert.Equal(expectedStart, rectangle.X);
            Assert.Equal(expectedStart, rectangle.Y);
            Assert.Equal(expectedSize, rectangle.Width);
            Assert.Equal(expectedSize, rectangle.Height);
        }
    }

    [Fact]
    public void ClearPolarityMacroFlashClears()
    {
        using var mat = DrawPlate(MillimeterHeader +
            """
            %AMDISC*1,1,2,0,0*%
            %ADD10R,4X4*%
            %ADD11DISC*%
            D10*
            X20000000Y20000000D03*
            %LPC*%
            D11*
            X20000000Y20000000D03*
            M02*
            """, SizeF.Empty);

        Assert.Equal(0, PixelAt(mat, 200, 200));
        Assert.Equal(255, PixelAt(mat, 218, 200)); // the pad outside of the disc
    }

    [Theory]
    // A circle with a hole flashed over a pad
    [InlineData("%ADD11C,2X1*%")]
    // A macro disc with a smaller disc with the exposure off flashed over a pad
    [InlineData("%AMHOLED*1,1,2,0,0*1,0,1,0,0*%\n%ADD11HOLED*%")]
    public void HolesShowWhatIsUnderThem(string aperture)
    {
        using var mat = DrawPlate(MillimeterHeader +
            $"%ADD10R,6X6*%\n{aperture}\nD10*\nX20000000Y20000000D03*\nD11*\nX20000000Y20000000D03*\nM02*\n",
            SizeF.Empty);

        Assert.Equal(255, PixelAt(mat, 200, 200)); // the pad under the hole
        Assert.Equal(255, PixelAt(mat, 208, 200)); // the ring
    }

    [Fact]
    public void HoleOnAnEmptyPlateStaysEmpty()
    {
        using var mat = DrawPlate(MillimeterHeader + "%ADD11C,2X1*%\nD11*\nX20000000Y20000000D03*\nM02*\n", SizeF.Empty);

        Assert.Equal(0, PixelAt(mat, 200, 200));
        Assert.Equal(255, PixelAt(mat, 208, 200));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClearFlashWithAHoleOnlyClearsTheRing(bool overCopper)
    {
        var pad = overCopper ? "D10*\nX20000000Y20000000D03*\n" : string.Empty;
        using var mat = DrawPlate(MillimeterHeader +
            $"%ADD10R,6X6*%\n%ADD11C,2X1*%\n{pad}%LPC*%\nD11*\nX20000000Y20000000D03*\nM02*\n", SizeF.Empty);

        // The hole keeps what was under it, the clear flash never adds copper
        Assert.Equal(overCopper ? 255 : 0, PixelAt(mat, 200, 200));
        Assert.Equal(0, PixelAt(mat, 208, 200));
    }

    [Fact]
    public void CoordinatesWithAPlusSignAreDrawn()
    {
        using var mat = DrawPlate(MillimeterHeader + "%ADD10C,2*%\nD10*\nX+20000000Y+20000000D03*\nM02*\n", SizeF.Empty);

        Assert.Equal(255, PixelAt(mat, 200, 200));
    }

    [Theory]
    // How Altium and Protel write it
    [InlineData("D03*")]
    // How Zuken writes it
    [InlineData("G55D03*")]
    public void FlashWithoutCoordinatesIsDrawnAtTheCurrentPoint(string flash)
    {
        var (mat, document) = DrawDocument(MillimeterHeader +
            $"""
            %ADD10R,2X1*%
            D10*
            X10000000Y20000000D02*
            {flash}
            X30000000D02*
            {flash}
            X50000000D02*
            M02*
            """);
        using (mat)
        {
            Assert.Equal(255, PixelAt(mat, 100, 200));
            Assert.Equal(255, PixelAt(mat, 300, 200));
            Assert.Equal(0, PixelAt(mat, 500, 200)); // only moved to
        }

        // Both pads also count for the auto center
        Assert.Equal(new RectangleF(10, 20, 20, 0), document.BoundsMm);
    }

    [Theory]
    // Allegro leaves the end point out when it is the same as the start point
    [InlineData("G03I-10000000J0D01*")]
    // Repeats the last D01
    [InlineData("D01*\nG03I-10000000J0*")]
    public void ArcWithoutCoordinatesIsAFullCircle(string arc)
    {
        var (mat, document) = DrawDocument(MillimeterHeader +
            $"""
            %ADD10C,1*%
            G75*
            D10*
            X30000000Y20000000D02*
            {arc}
            M02*
            """);
        using (mat)
        {
            Assert.Equal(255, PixelAt(mat, 300, 200));
            Assert.Equal(255, PixelAt(mat, 200, 100));
            Assert.Equal(255, PixelAt(mat, 100, 200));
            Assert.Equal(255, PixelAt(mat, 200, 300));
            Assert.Equal(0, PixelAt(mat, 200, 200));
        }

        // The whole circle counts for the auto center, not only its start point
        Assert.Equal(new RectangleF(10, 10, 20, 20), document.BoundsMm);
    }

    [Theory]
    // Counterclockwise over the top, clockwise under the bottom
    [InlineData("G03", 20)]
    [InlineData("G02", 10)]
    public void ArcBoundsOnlyIncludeTheSweptSide(string direction, float y)
    {
        var (mat, document) = DrawDocument(MillimeterHeader +
            $"""
            %ADD10C,1*%
            G75*
            D10*
            X30000000Y20000000D02*
            {direction}X10000000Y20000000I-10000000J0D01*
            M02*
            """);
        mat.Dispose();

        Assert.Equal(new RectangleF(10, y, 20, 10), document.BoundsMm);
    }

    [Fact]
    public void MovesInsideARegionDoNotCountForTheBounds()
    {
        var (mat, document) = DrawDocument(MillimeterHeader +
            """
            G36*
            D02*
            X20000000Y20000000D02*
            X30000000D01*
            Y30000000D01*
            X20000000Y20000000D01*
            G37*
            M02*
            """);
        mat.Dispose();

        Assert.Equal(new RectangleF(20, 20, 10, 10), document.BoundsMm);
    }

    [Fact]
    public void OperationsWithoutCoordinatesInsideARegionKeepItsShape()
    {
        // Altium writes a D01 alone between the segments of a region
        using var mat = DrawPlate(MillimeterHeader +
            """
            G36*
            X10000000Y10000000D02*
            X20000000D01*
            D01*
            Y20000000D01*
            X10000000D01*
            Y10000000D01*
            D02*
            G37*
            M02*
            """, SizeF.Empty);

        Assert.Equal(new Rectangle(100, 100, 101, 101), CvInvoke.BoundingRectangle(mat));
        Assert.Equal(101 * 101, CvInvoke.CountNonZero(mat));
    }

    [Fact]
    public void SeveralCommandsInOneExtendedBlockAreAllRead()
    {
        // The MO command after FS in the same block was lost and the inch file was read as millimeters
        using var mat = DrawPlate(
            """
            %FSLAX24Y24*MOIN*%
            %ADD10C,0.05*%
            D10*
            X5000Y5000D03*
            M02*
            """, SizeF.Empty);

        Assert.Equal(255, PixelAt(mat, 127, 127)); // 0.5 inch
        Assert.InRange(CvInvoke.BoundingRectangle(mat).Width, 12, 15); // 0.05 inch
    }

    [Fact]
    public void PercentSignInACommentIsText()
    {
        // Eagle writes the X2 attributes as comments, everything after the first one was read as a single command
        using var mat = DrawPlate(
            """
            G04 EAGLE Gerber X2 export*
            G04 #@! %TF.Part,Single*
            G75*
            %MOMM*%
            %FSLAX34Y34*%
            %LPD*%
            G01*
            %ADD10C,2.000000*%
            D10*
            X200000Y200000D03*
            M02*
            """, SizeF.Empty);

        Assert.Equal(255, PixelAt(mat, 200, 200));
    }

    [Fact]
    public void UnsupportedCommandsAreReported()
    {
        var (mat, document) = DrawDocument(MillimeterHeader +
            """
            %ADD10C,1*%
            %SRX2Y2I10J10*%
            D10*
            X20000000Y20000000D03*
            %SR*%
            %LMX*%
            M02*
            """);
        using (mat)
        {
            Assert.Equal(["LM", "SR"], document.UnsupportedCommands.Order());
        }
    }
}
