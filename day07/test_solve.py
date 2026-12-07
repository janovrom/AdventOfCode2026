import unittest

import numpy as np

from solve import solve


class SolveTests(unittest.TestCase):
    def test_unique_x_with_free_variables(self):
        matrix = {
            "Names": ["A", "B", "X"],
            "Rows": [
                {"Coefficients": {"A": 1, "B": 1}, "X": 8, "Y": -2},
                {"Coefficients": {"X": 2, "A": -1, "B": -1}, "X": 0, "Y": 0},
            ],
        }
        np.testing.assert_allclose(solve(matrix), [4, -1], atol=1e-9)

    def test_undetermined_x_is_rejected(self):
        matrix = {
            "Names": ["A", "X"],
            "Rows": [{"Coefficients": {"X": 1, "A": -1}, "X": 2, "Y": 3}],
        }
        with self.assertRaisesRegex(ValueError, "not uniquely determined"):
            solve(matrix)

    def test_inconsistent_equations_are_rejected(self):
        matrix = {
            "Names": ["X"],
            "Rows": [
                {"Coefficients": {"X": 1}, "X": 1, "Y": 2},
                {"Coefficients": {"X": 1}, "X": 3, "Y": 2},
            ],
        }
        with self.assertRaisesRegex(ValueError, "inconsistent"):
            solve(matrix)


if __name__ == "__main__":
    unittest.main()
