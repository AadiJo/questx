using System;
using Meta.XR;
using QuestX.Camera;
using UnityEngine;

// Sensor-to-image intrinsics: Meta's centered crop to the image aspect, then a uniform scale.
internal static class IntrinsicsChecks
{
    public static int Run()
    {
        int assertions = 0;
        var sensor = new PassthroughCameraAccess.CameraIntrinsics
        {
            FocalLength = (868.5f, 869.25f),
            PrincipalPoint = (642.75f, 631.5f),
            SensorResolution = (1280, 1280),
        };

        void Expect((int w, int h) image, double fx, double fy, double cx, double cy, string name)
        {
            if (!ImageIntrinsics.TryFromSensor(sensor, image, out var actual))
                throw new Exception($"{name}: conversion failed");
            const double tolerance = 1e-3;
            if (Math.Abs(actual.FocalLength.x - fx) > tolerance
                || Math.Abs(actual.FocalLength.y - fy) > tolerance
                || Math.Abs(actual.PrincipalPoint.x - cx) > tolerance
                || Math.Abs(actual.PrincipalPoint.y - cy) > tolerance
                || actual.SensorResolution.x != sensor.SensorResolution.x
                || actual.SensorResolution.y != sensor.SensorResolution.y)
                throw new Exception(
                    $"{name}: got ({actual.FocalLength.x}, {actual.FocalLength.y}, "
                        + $"{actual.PrincipalPoint.x}, {actual.PrincipalPoint.y})");
            assertions++;
        }

        Expect((1280, 1280), 868.5, 869.25, 642.75, 631.5, "image matches sensor");
        Expect((640, 640), 434.25, 434.625, 321.375, 315.75, "same aspect scales everything");
        // 1280x960 keeps the middle 960 sensor rows, starting at row 160.
        Expect((1280, 960), 868.5, 869.25, 642.75, 471.5, "wider image crops rows");
        Expect((640, 480), 434.25, 434.625, 321.375, 235.75, "wider and smaller crops then scales");
        // 960x1280 keeps the middle 960 sensor columns, starting at column 160.
        Expect((960, 1280), 868.5, 869.25, 482.75, 631.5, "taller image crops columns");

        foreach (var (image, sensorSize, focal) in new[]
        {
            ((0, 480), (1280, 1280), 868.5f),
            ((640, 480), (0, 1280), 868.5f),
            ((640, 480), (1280, 1280), 0f),
            ((640, 480), (1280, 1280), float.NaN),
            ((640, 480), (1280, 1280), float.PositiveInfinity),
        })
        {
            var bad = sensor;
            bad.SensorResolution = sensorSize;
            bad.FocalLength = (focal, focal);
            if (ImageIntrinsics.TryFromSensor(bad, image, out _))
                throw new Exception($"accepted unusable intrinsics {image} {sensorSize} {focal}");
            assertions++;
        }
        var nanCenter = sensor;
        nanCenter.PrincipalPoint = (float.NaN, 631.5f);
        if (ImageIntrinsics.TryFromSensor(nanCenter, (640, 480), out _))
            throw new Exception("accepted a NaN principal point");
        assertions++;
        return assertions;
    }
}
