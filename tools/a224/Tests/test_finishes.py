"""Physical response of the six stock hull finishes, after RGBA8 quantization."""
import json
from pathlib import Path
import unittest


class FinishTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        profiles = Path(__file__).resolve().parents[1] / "grid" / "surfaces.json"
        table = json.loads(profiles.read_bytes())
        cls.surface = {part: tuple(round(channel * 255) for channel in values)
                       for part, values in table.items()}

    def test_foundries_keep_distinct_response_on_the_same_plate(self):
        finishes = ("armor_ceramic", "titan_plate", "salvage_plate",
                    "fired_plate", "armor_bio", "armor_crystal")
        responses = set()
        for part in finishes:
            height, roughness, metal = self.surface[part]
            self.assertGreater(height, self.surface["truss"][0])
            self.assertLess(height, self.surface["bridge"][0])
            responses.add((roughness, metal))
        self.assertEqual(len(responses), len(finishes))

    def test_coating_and_firing_dull_machined_reflections(self):
        for part in ("armor_ceramic", "armor_plate", "fired_plate", "salvage_plate"):
            with self.subTest(part=part):
                _, roughness, metal = self.surface[part]
                self.assertGreater(roughness, self.surface["titan_plate"][1])
                self.assertLess(metal, self.surface["titan_plate"][2])
