using UnityEngine;
using System;

namespace QuantumScatter
{
    // Compute Shader Version of code to generate Huygens Patterns
    public class HuygensCS : MonoBehaviour
    {
        public ComputeShader csHuygensMath;

        struct ApertureDef
        {
            public double PixelPosX;
            public double PixelPosY;
            public double PixelWidth;
            public double PixelHeight;

            public ApertureDef(double x, double y, double w, double h, double pixelsPerMetre)
            {
                PixelPosX = x / pixelsPerMetre;
                PixelPosY = y / pixelsPerMetre;
                PixelWidth = w / pixelsPerMetre;
                PixelHeight = h / pixelsPerMetre;
            }
        }
        struct RWComplex
        {
            public double re;
            public double im;
        }

        // Compute shader version of mixing the grating pattern with the scattering pattern to produce intermediate pattern as seen in near field
        ComputeBuffer expectationX;
        ComputeBuffer expectationY;
        ComputeBuffer convolveResult;

        public bool ApplyGratingToExpect(ref float[,] IntensityMap, float[] ExpectX, float[] ExpectY, float plotWidth, Vector2Int pixelsXY, float apertureWidth, float apertureHeight, float columnPitch, float rowPitch, int numColumns, int numRows)
        {
            float maxIntensity = 0;
            if (numColumns <= 0 || numRows <= 0)
                return false;
            int kernel = csHuygensMath.FindKernel("CSApplyGratingToExpect");

            int mapPixelsX = (pixelsXY.x / 2) + 1;
            int mapPixelsY = (pixelsXY.y / 2) + 1;
            int blocksAcross = (mapPixelsX + 8) / 8;
            int blocksDown = (mapPixelsY + 8) / 8;

            try
            {
                expectationX = new ComputeBuffer(ExpectX.Length, sizeof(float));
                csHuygensMath.SetBuffer(kernel, "expectX", expectationX);
                expectationX.SetData(ExpectX);
                expectationY = new ComputeBuffer(ExpectY.Length, sizeof(float));
                csHuygensMath.SetBuffer(kernel, "expectY", expectationY);
                expectationY.SetData(ExpectY);
                //float4 laserColor;
                csHuygensMath.SetInt("pixelsWide", mapPixelsX);
                csHuygensMath.SetInt("pixelsHigh", mapPixelsY);
                csHuygensMath.SetInt("gratingRows", numRows);
                csHuygensMath.SetInt("gratingColumns", numColumns);
                csHuygensMath.SetInt("outputRowLen", blocksAcross * 8);
                float pxPerMetre = (pixelsXY.x) / plotWidth;
                csHuygensMath.SetFloat("gratingRowPitchPx", rowPitch * pxPerMetre);
                csHuygensMath.SetFloat("gratingColPitchPx", columnPitch * pxPerMetre);
                csHuygensMath.SetFloat("apertureWidthPx", apertureWidth * pxPerMetre);
                csHuygensMath.SetFloat("apertureHeightPx", apertureHeight * pxPerMetre);

                IntensityMap = new float[mapPixelsX + 1, mapPixelsY + 1];
                float[] gratedPixels = new float[blocksAcross * blocksDown * 64];
                convolveResult = new ComputeBuffer(blocksDown * blocksAcross * 64, sizeof(float), ComputeBufferType.Default);
                csHuygensMath.SetBuffer(kernel, "gratedPixels", convolveResult);
                convolveResult.SetData(gratedPixels);
                csHuygensMath.Dispatch(kernel, blocksAcross, blocksDown, 1);
                convolveResult.GetData(gratedPixels);
                float tmp;
                for (int yPix = 0; yPix < mapPixelsY; yPix++)
                {
                    int yOffset = yPix * (blocksAcross * 8);
                    for (int xPix = 0; xPix < mapPixelsX; xPix++)
                    {
                        tmp = gratedPixels[xPix + yOffset];
                        if (maxIntensity < tmp)
                            maxIntensity = tmp;
                        IntensityMap[xPix, yPix] = tmp;
                    }
                }
                expectationY.Release();
                expectationX.Release();
                convolveResult.Release();
                maxIntensity *= 0.3f;
                for (int yPix = 0; yPix < mapPixelsY; yPix++)
                {
                    for (int xPix = 0; xPix < mapPixelsX; xPix++)
                    {
                        IntensityMap[xPix, yPix] /= maxIntensity;
                    }
                }
            }
            catch(Exception e)
            {
                Debug.LogException(e,this);
                expectationY.Release();
                expectationX.Release();
                convolveResult.Release();
                return false;
            }
            return true;
        }
        /*
        // Just a straight bitmap of the geometric shadow of a grating
        */
        public bool GetShadowMap(ref float[,] intensityMap, double plotWidth, Vector2Int pixelsXY, double apertureWidth, double apertureHeight, double columnPitch, double rowPitch, int numColumns, int numRows)
        {
            int mapPixelsX = (pixelsXY.x / 2) + 1;
            int mapPixelsY = (pixelsXY.y / 2) + 1;
            intensityMap = new float[mapPixelsX + 1, mapPixelsY + 1];
            double pixelPitch = plotWidth / pixelsXY.x;
            if ((numColumns > 0) && (numRows > 0))
            {
                try
                {
                    // Set up and array of aperture defintions
                    ApertureDef[] apertures = new ApertureDef[numRows * numColumns];
                    double rowPos = ((numRows - 1) * -rowPitch) / 2;
                    for (int nRow = 0; nRow < numRows; nRow++)
                    {
                        double colPos = ((numColumns - 1) * -columnPitch) / 2;
                        for (int nCol = 0; nCol < numColumns; nCol++)
                        {
                            apertures[nRow * numColumns + nCol] = new ApertureDef(colPos, rowPos, apertureWidth, apertureHeight, pixelPitch);
                            colPos += columnPitch;
                        }
                        rowPos += rowPitch;
                    }
                    for (int nAperture = 0; nAperture < apertures.Length; nAperture++)
                    {
                        int nWidth = (int)apertures[nAperture].PixelWidth;
                        int nHigh = (int)apertures[nAperture].PixelHeight;
                        Vector2 pCentre = new Vector2((float)apertures[nAperture].PixelPosX, (float)apertures[nAperture].PixelPosY);
                        int xLeft = (int)(pCentre.x - (float)(apertures[nAperture].PixelWidth / 2));
                        int yBottom = (int)(pCentre.y - (float)(apertures[nAperture].PixelHeight / 2));
                        int xPix, yPix;
                        for (int nCol = 0; nCol < nWidth; nCol++)
                        {
                            xPix = nCol + xLeft;
                            if ((xPix < mapPixelsX) && (xPix >= 0))
                            {
                                for (int nRow = 0; nRow < nHigh; nRow++)
                                {
                                    yPix = nRow + yBottom;
                                    if ((yPix >= 0) && (yPix < mapPixelsY))
                                        intensityMap[xPix, yPix] = 1.0f;
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e, this);
                    return false;
                }
            }
            return true;
        }


        ComputeBuffer CBpixelPhasorsOut;
        ComputeBuffer CBphaseAmpPixelMap;
        RWComplex[] phasorsOut;
        int prevPhasorArrayDim = 0;
        int prevPixelArrayColumns = 0;
        int prevPixelArrayRows = 0;
        int mapPixelsX;
        int mapPixelsY;

        private void OnDisable()
        {
            if (CBpixelPhasorsOut is not null)
            {
                CBpixelPhasorsOut.Release();
                CBpixelPhasorsOut = null;
            }
            if (CBphaseAmpPixelMap is not null)
            {
                CBphaseAmpPixelMap.Release();
                CBpixelPhasorsOut = null;
            }
            phasorsOut = null;

        }
        
        Vector2[] phaseAmplitudeMap;
        public bool GetHuygensMapCS(ref float[,] intensityMap, float plotWidth, Vector2Int pixelsXY, float screenDistance, float lambdaNanometres,
                                    double apertureWidth, double apertureHeight, double columnPitch, double rowPitch, int numColumns, int numRows)
        {
            mapPixelsX = (pixelsXY.x / 2) + 1;
            mapPixelsY = (pixelsXY.y / 2) + 1;

            double pixelSpacing = plotWidth / pixelsXY.x;
            double pxPerMetre = pixelsXY.x / plotWidth;
            if ((numColumns <= 0) || (numRows <= 0) || (screenDistance < 0.1))
                return false;
            int kernel = csHuygensMath.FindKernel("CSGetHuygensMap");
            int blocksAcross = (mapPixelsX + 8) / 8;
            int blocksDown = (mapPixelsY + 8) / 8;
            double pixelDistanceCentre = screenDistance / pixelSpacing;
            double pixelDistanceCentreSq = pixelDistanceCentre * pixelDistanceCentre;

            // Set up the output dimensions to the Compute Shader
            csHuygensMath.SetInt("pixelsWide", mapPixelsX);
            csHuygensMath.SetInt("pixelsHigh", mapPixelsY);
            csHuygensMath.SetInt("outputRowLen", blocksAcross * 8);

            // Set up the grating parameters for the Compute Shader
            csHuygensMath.SetInt("gratingRows", numRows);
            csHuygensMath.SetInt("gratingColumns", numColumns);
            csHuygensMath.SetFloat("gratingRowPitchPx", (float)(rowPitch * pxPerMetre));
            csHuygensMath.SetFloat("gratingColPitchPx", (float)(columnPitch * pxPerMetre));
            csHuygensMath.SetFloat("apertureWidthPx", (float)(apertureWidth * pxPerMetre));
            csHuygensMath.SetFloat("apertureHeightPx", (float)(apertureHeight * pxPerMetre));

            float gratingWidthPx = (float)(((apertureWidth * numColumns) + (columnPitch * (numColumns - 1))) * pxPerMetre);
            float gratingHeightPx = (float)(((apertureHeight * numRows) + (rowPitch * (numRows - 1))) * pxPerMetre);
            int pixelPhaseColumns = (int)(gratingWidthPx + 1) + mapPixelsX;
            int pixelPhaseRows = (int)(gratingHeightPx + 1) + mapPixelsY;
            int pixelArraySize = pixelPhaseRows * pixelPhaseColumns;
            bool pixelDimsAltered = (prevPixelArrayColumns != pixelPhaseColumns) || (prevPixelArrayRows != pixelPhaseRows);
            csHuygensMath.SetInt("pixelPhaseColumns", pixelPhaseColumns);
            csHuygensMath.SetInt("pixelPhaseRows", pixelPhaseRows);
            if ((phaseAmplitudeMap is null) || pixelDimsAltered)
            {
                prevPixelArrayColumns = pixelPhaseColumns;
                prevPixelArrayRows = pixelPhaseRows;
                phaseAmplitudeMap = new Vector2[pixelArraySize];
            }
            double lambdaPerPixel = pixelSpacing / (lambdaNanometres * 1.0e-9);
            double pixelDistance;
            double pixelDelta;
            Vector2 lambdaAmp = Vector2.zero;
            int pxCol, pxRow;
            // Fill the pixel XY array with DistanceDeltas and Amplitudes
            int pixelGridMax = Mathf.Max(pixelPhaseRows, pixelPhaseColumns);
            for (int gridA = 0; gridA <= pixelGridMax; gridA++)
            {
                for (int gridB = gridA; gridB <= pixelGridMax; gridB++)
                {
                    try
                    {
                        pixelDistance = Math.Sqrt((gridA * gridA) + (gridB * gridB) + pixelDistanceCentreSq);
                        pixelDelta = pixelDistance - pixelDistanceCentre;
                        lambdaAmp.x = (float)(pixelDelta * lambdaPerPixel);
                        lambdaAmp.y = (float)(pixelDistanceCentre / pixelDistance);
                        pxCol = gridA; pxRow = gridB;
                        // Stick in row,col
                        if ((pxCol < pixelPhaseColumns) && (pxRow < pixelPhaseRows))
                            phaseAmplitudeMap[pxCol + (pxRow * pixelPhaseColumns)] = lambdaAmp;
                        pxCol = gridB; pxRow = gridA;
                        // Stick in col,row
                        if ((pxCol < pixelPhaseColumns) && (pxRow < pixelPhaseRows))
                            phaseAmplitudeMap[pxCol + (pxRow * pixelPhaseColumns)] = lambdaAmp;
                    }
                    catch
                    {
                        Debug.Log(string.Format("At A:{0} B:{1}", gridA, gridB));

                    }
                }
            }
            // Send Across the map of lambda differences and amplitudes;
            try
            {
                if ((CBphaseAmpPixelMap is null) || pixelDimsAltered)
                {
                    CBphaseAmpPixelMap = new ComputeBuffer(pixelArraySize, 2 * sizeof(float), ComputeBufferType.Default);
                }
                csHuygensMath.SetBuffer(kernel, "phaseAmpPixelMap", CBphaseAmpPixelMap);
                CBphaseAmpPixelMap.SetData(phaseAmplitudeMap);
                // Send Across the output buffer

                int phasorArrayDim = blocksAcross * blocksDown;
                if ((phasorsOut is null) || (CBpixelPhasorsOut is null) || (prevPhasorArrayDim != phasorArrayDim))
                {
                    prevPhasorArrayDim = phasorArrayDim;
                    phasorsOut = new RWComplex[phasorArrayDim * 64];
                    CBpixelPhasorsOut = new ComputeBuffer(phasorArrayDim * 64, 2 * sizeof(double), ComputeBufferType.Default);
                }
                csHuygensMath.SetBuffer(kernel, "pixelPhasorsOut", CBpixelPhasorsOut);
                CBpixelPhasorsOut.SetData(phasorsOut);
                csHuygensMath.Dispatch(kernel, blocksAcross, blocksDown, 1);
                CBpixelPhasorsOut.GetData(phasorsOut);

                intensityMap = new float[mapPixelsX + 1, mapPixelsY + 1];
                float prevMax = 0;
                float maxIntensity = -1f;
                float tmp;
                for (int nPlotY = mapPixelsY - 1; nPlotY >= 0; nPlotY--)
                {
                    int rowOffset = nPlotY * blocksAcross * 8;
                    // For each row of the plot
                    for (int nPlotX = mapPixelsX - 1; nPlotX >= 0; nPlotX--)
                    {
                        tmp = (float)Math.Sqrt((phasorsOut[nPlotX + rowOffset].re) * (phasorsOut[nPlotX + rowOffset].re) + (phasorsOut[nPlotX + rowOffset].im) * (phasorsOut[nPlotX + rowOffset].im));
                        tmp *= tmp;
                        if (maxIntensity < tmp)
                        {
                            prevMax = maxIntensity;
                            maxIntensity = tmp;
                        }
                        intensityMap[nPlotX, nPlotY] = tmp;
                    }
                }

                //CBphaseAmpPixelMap.Release();
                //CBpixelPhasorsOut.Release();
                maxIntensity *= 0.4f;
                for (int nPlotX = 0; nPlotX < mapPixelsX; nPlotX++)
                {
                    // For each row of the plot
                    for (int nPlotY = 0; nPlotY < mapPixelsY; nPlotY++)
                    {
                        // Normalize (ish)
                        intensityMap[nPlotX, nPlotY] /= maxIntensity;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex, this);
                //CBphaseAmpPixelMap.Release();
                //CBpixelPhasorsOut.Release();
                return false;
            }

            return true;
        }

    }
}