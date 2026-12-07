using System;
using QuestX.Network;
using QuestX.VioQuality;

/// <summary>
/// Checks the head motion peaks behind /v2/vioMotion and its layout. Each check names the failure it guards against.
/// </summary>
static class HeadMotionChecks
{
    static readonly Vec3d Still = new Vec3d(0, 0, 0);

    static bool Near(double actual, double expected) => Math.Abs(actual - expected) < 1e-9;

    public static void Run(Action<bool, string> check)
    {
        // A single frame has no velocity difference, so it must not report a measurement.
        var peaks = new HeadMotionPeaks();
        peaks.Add(0, new Vec3d(3, 0, 0), new Vec3d(0, 0, 5));
        var first = peaks.Take();
        check(first.Frames == 0 && first.PeakAccelerationMetersPerSecSq == 0 && first.PeakAngularSpeedRadPerSec == 0,
            "head motion: one frame alone measures nothing");

        // The magnitude must be |dv| / dt, with the angular speed of the newer frame.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, Still, Still);
        peaks.Add(0.01, new Vec3d(0.03, 0.04, 0), new Vec3d(0, 1.5, 2));
        var step = peaks.Take();
        check(step.Frames == 1 && Near(step.PeakAccelerationMetersPerSecSq, 5),
            "head motion: acceleration is the velocity change over the frame time");
        check(Near(step.PeakAngularSpeedRadPerSec, 2.5), "head motion: angular speed is the vector magnitude");

        // A turn at constant speed is acceleration; comparing speeds alone would report zero.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, new Vec3d(1, 0, 0), Still);
        peaks.Add(0.01, new Vec3d(0, 1, 0), Still);
        check(Near(peaks.Take().PeakAccelerationMetersPerSecSq, Math.Sqrt(2) / 0.01),
            "head motion: a change of direction at constant speed counts");

        // MainUpdate can run several times in one frame. A repeat at the same time must not divide by zero
        // or replace the reference frame.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, Still, Still);
        peaks.Add(0, new Vec3d(9, 9, 9), new Vec3d(9, 9, 9));
        peaks.Add(0.01, new Vec3d(0.05, 0, 0), Still);
        var repeat = peaks.Take();
        check(repeat.Frames == 1 && Near(repeat.PeakAccelerationMetersPerSecSq, 5)
            && repeat.PeakAngularSpeedRadPerSec == 0, "head motion: a same-time repeat is ignored");

        // Frames closer than the minimum spacing would amplify velocity noise; the difference spans them instead.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, Still, Still);
        peaks.Add(HeadMotionPeaks.MinFrameSeconds / 4, new Vec3d(0.01, 0, 0), new Vec3d(0, 0, 7));
        peaks.Add(0.011, new Vec3d(0.011, 0, 0), Still);
        var close = peaks.Take();
        check(close.Frames == 1 && Near(close.PeakAccelerationMetersPerSecSq, 1)
            && close.PeakAngularSpeedRadPerSec == 0, "head motion: a frame inside the minimum spacing is skipped");

        // A recenter rotates the tracking frame, so a difference across a tracking break is not motion.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, new Vec3d(1, 0, 0), Still);
        peaks.Break();
        peaks.Add(0.01, new Vec3d(-1, 0, 0), Still);
        check(peaks.Take().Frames == 0, "head motion: no difference is taken across a tracking break");
        peaks.Add(0.02, new Vec3d(-1, 0, 0), Still);
        var resumed = peaks.Take();
        check(resumed.Frames == 1 && resumed.PeakAccelerationMetersPerSecSq == 0,
            "head motion: measurement resumes from the first frame after a break");

        // A clock that steps backwards must restart the reference, not produce a negative interval.
        peaks = new HeadMotionPeaks();
        peaks.Add(1, Still, Still);
        peaks.Add(0.5, new Vec3d(5, 0, 0), Still);
        check(peaks.Take().Frames == 0, "head motion: time going backwards restarts the reference");
        peaks.Add(0.51, new Vec3d(5, 0, 0), Still);
        var restarted = peaks.Take();
        check(restarted.Frames == 1 && restarted.PeakAccelerationMetersPerSecSq == 0,
            "head motion: the frame after a backwards step is the new reference");

        // One bad runtime value must not turn every later report into NaN.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, Still, Still);
        peaks.Add(0.01, new Vec3d(double.NaN, 0, 0), Still);
        peaks.Add(0.02, Still, new Vec3d(0, double.PositiveInfinity, 0));
        peaks.Add(0.03, new Vec3d(0.02, 0, 0), Still);
        check(peaks.Take().Frames == 0, "head motion: a non-finite frame breaks the sequence");
        peaks.Add(0.04, new Vec3d(0.04, 0, 0), new Vec3d(0, 0, 1));
        var finite = peaks.Take();
        check(finite.Frames == 1 && Near(finite.PeakAccelerationMetersPerSecSq, 2)
            && Near(finite.PeakAngularSpeedRadPerSec, 1), "head motion: finite frames after a bad one are measured");
        peaks.Add(0.05, new Vec3d(0.04, 0, 0), Still);
        peaks.Add(double.NaN, new Vec3d(1, 0, 0), Still);
        peaks.Add(0.06, new Vec3d(0.04, 0, 0), Still);
        var badTime = peaks.Take();
        check(double.IsFinite(badTime.PeakAccelerationMetersPerSecSq) && double.IsFinite(badTime.PeakAngularSpeedRadPerSec),
            "head motion: a non-finite time never reaches a report");

        // The report holds the largest value in the window, not the last one.
        peaks = new HeadMotionPeaks();
        peaks.Add(0, Still, Still);
        peaks.Add(0.01, new Vec3d(0.2, 0, 0), new Vec3d(0, 0, 3));
        peaks.Add(0.02, new Vec3d(0.2, 0, 0), Still);
        peaks.Add(0.03, new Vec3d(0.2, 0, 0), Still);
        var spike = peaks.Take();
        check(spike.Frames == 3 && Near(spike.PeakAccelerationMetersPerSecSq, 20)
            && Near(spike.PeakAngularSpeedRadPerSec, 3), "head motion: a spike outlasts quieter frames in its window");

        // A robot that reads only the latest value can miss one report, so a spike stays for one more report.
        peaks.Add(0.04, new Vec3d(0.2, 0, 0), Still);
        var held = peaks.Take();
        check(held.Frames == 4 && Near(held.PeakAccelerationMetersPerSecSq, 20)
            && Near(held.PeakAngularSpeedRadPerSec, 3), "head motion: a spike is repeated in the next report");

        // The hold must end, or one hit would lower VIO trust forever.
        peaks.Add(0.05, new Vec3d(0.2, 0, 0), Still);
        var expired = peaks.Take();
        check(expired.Frames == 2 && expired.PeakAccelerationMetersPerSecSq == 0
            && expired.PeakAngularSpeedRadPerSec == 0, "head motion: a spike expires after two reports");
        var empty = peaks.Take();
        check(empty.Frames == 1, "head motion: a report without new frames still carries the previous window");
        check(peaks.Take().Frames == 0, "head motion: two reports without frames measure nothing");

        // Layout of /v2/vioMotion, with sequence and capture time wider than 32 bits.
        var wire = new double[MeasurementWireFormat.VioMotionLength];
        MeasurementWireFormat.WriteVioMotion(wire, (1UL << 32) + 7, (3L << 32) + 987654321, 4.5, new HeadMotionSample
        {
            Frames = 16,
            PeakAccelerationMetersPerSecSq = 12.5,
            PeakAngularSpeedRadPerSec = 3.25,
        });
        check(wire.Length == 8, "vioMotion is 8 doubles");
        check(wire[0] == 7 && wire[1] == 1 && wire[2] == 987654321 && wire[3] == 3 && wire[4] == 4.5,
            "vioMotion sequence, capture time, and app time words");
        check(wire[5] == 16 && wire[6] == 12.5 && wire[7] == 3.25,
            "vioMotion frames, peak acceleration, and peak angular speed");
        check(MeasurementWireFormat.VioQualityLength == 25,
            "vioQuality keeps 25 doubles; robot readers check that length exactly");
    }
}
