using System;

namespace QuestX.QuestX.AprilTag
{
    internal static class LinearSolver
    {
        /// <summary>
        /// Solves the n-by-n system a x = b by Gaussian elimination with partial pivoting.
        /// Overwrites a, and replaces b with the solution.
        /// </summary>
        /// <param name="minPivot">Largest pivot magnitude treated as singular.</param>
        /// <returns>False if a pivot is not above <paramref name="minPivot"/> or the solution
        /// is not finite.</returns>
        public static bool TrySolveInPlace(double[,] a, double[] b, int n, double minPivot)
        {
            for (int column = 0; column < n; column++)
            {
                int pivot = column;
                for (int r = column + 1; r < n; r++)
                {
                    if (Math.Abs(a[r, column]) > Math.Abs(a[pivot, column]))
                    {
                        pivot = r;
                    }
                }
                if (!(Math.Abs(a[pivot, column]) > minPivot))
                {
                    return false;
                }
                if (pivot != column)
                {
                    for (int c = 0; c < n; c++)
                    {
                        (a[column, c], a[pivot, c]) = (a[pivot, c], a[column, c]);
                    }
                    (b[column], b[pivot]) = (b[pivot], b[column]);
                }
                for (int r = column + 1; r < n; r++)
                {
                    double factor = a[r, column] / a[column, column];
                    for (int c = column; c < n; c++)
                    {
                        a[r, c] -= factor * a[column, c];
                    }
                    b[r] -= factor * b[column];
                }
            }
            for (int r = n - 1; r >= 0; r--)
            {
                double sum = b[r];
                for (int c = r + 1; c < n; c++)
                {
                    sum -= a[r, c] * b[c];
                }
                b[r] = sum / a[r, r];
                if (!double.IsFinite(b[r]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
