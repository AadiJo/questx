using System;

namespace QuestX.VioQuality
{
    /// <summary>One /QuestX/v2/vioMotion report (see MeasurementWireFormat.WriteVioMotion).</summary>
    public struct HeadMotionSample
    {
        /// <summary>Velocity differences measured in the window. Zero means the peaks were not measured.</summary>
        public int Frames;
        public double PeakAccelerationMetersPerSecSq;
        public double PeakAngularSpeedRadPerSec;
    }

    /// <summary>
    /// Tracks how hard the headset was shaken between reports, so a robot can trust VIO less after a hit.
    ///
    /// The runtime reports no acceleration under OpenXR, so acceleration is the change in the runtime's head
    /// velocity between consecutive frames divided by the frame time. Feed one frame at a time with
    /// <see cref="Add"/>, call <see cref="Break"/> whenever the headset is not tracking, and call
    /// <see cref="Take"/> once per report. A report covers the frames since the previous report plus the window
    /// before that, so a robot that reads only the latest value still sees a spike after missing one report.
    /// </summary>
    public sealed class HeadMotionPeaks
    {
        /// <summary>
        /// Frames closer together than this are skipped (s). Repeats inside one Unity frame share a time, and a
        /// very short interval turns velocity noise into a large false acceleration.
        /// </summary>
        public const double MinFrameSeconds = 0.004;

        private bool hasReference;
        private double referenceTime;
        private Vec3d referenceVelocity;
        private HeadMotionSample current;
        private HeadMotionSample previous;

        /// <summary>Adds one frame of runtime head motion. Both vectors must stay in one fixed frame between breaks.</summary>
        /// <param name="time">Frame time in seconds</param>
        /// <param name="velocity">Head linear velocity, m/s</param>
        /// <param name="angularVelocity">Head angular velocity, rad/s</param>
        public void Add(double time, Vec3d velocity, Vec3d angularVelocity)
        {
            double angularSpeed = Math.Sqrt(angularVelocity.SquaredLength);
            if (
                !double.IsFinite(time)
                || !double.IsFinite(velocity.SquaredLength)
                || !double.IsFinite(angularSpeed)
            )
            {
                Break();
                return;
            }

            double dt = time - referenceTime;
            if (hasReference && dt >= 0)
            {
                if (dt < MinFrameSeconds)
                    return;
                double acceleration = Math.Sqrt((velocity - referenceVelocity).SquaredLength) / dt;
                current.Frames++;
                current.PeakAccelerationMetersPerSecSq = Math.Max(
                    current.PeakAccelerationMetersPerSecSq,
                    acceleration
                );
                current.PeakAngularSpeedRadPerSec = Math.Max(
                    current.PeakAngularSpeedRadPerSec,
                    angularSpeed
                );
            }

            // Also reached without a usable reference: this frame starts a new sequence.
            hasReference = true;
            referenceTime = time;
            referenceVelocity = velocity;
        }

        /// <summary>Forgets the reference frame so no difference is taken across a tracking gap.</summary>
        public void Break()
        {
            hasReference = false;
        }

        /// <summary>Returns the peaks over this window and the one before it, then starts a new window.</summary>
        public HeadMotionSample Take()
        {
            var report = new HeadMotionSample
            {
                Frames = current.Frames + previous.Frames,
                PeakAccelerationMetersPerSecSq = Math.Max(
                    current.PeakAccelerationMetersPerSecSq,
                    previous.PeakAccelerationMetersPerSecSq
                ),
                PeakAngularSpeedRadPerSec = Math.Max(
                    current.PeakAngularSpeedRadPerSec,
                    previous.PeakAngularSpeedRadPerSec
                ),
            };
            previous = current;
            current = default;
            return report;
        }
    }
}
