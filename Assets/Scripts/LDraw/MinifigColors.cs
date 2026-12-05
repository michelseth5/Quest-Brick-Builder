using System;
using System.Collections.Generic;

namespace LDrawImport
{
    /// <summary>
    /// Rebrickable's minifig arm/hand color codes (the cXX / hYY digits in 973cXXhYY…),
    /// mapped to LDraw color codes. Source: Rebrickable's "Minifigure Parts Naming and
    /// Numbering Standards" (table 01–83) with the LDraw codes from its colors API.
    /// </summary>
    public static class MinifigColors
    {
        static readonly Dictionary<string, int> Codes =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["01"] = 14,    // Yellow
                ["02"] = 78,    // Light Nougat
                ["03"] = 0,     // Black
                ["04"] = 321,   // Dark Azure
                ["05"] = 272,   // Dark Blue
                ["06"] = 10,    // Bright Green
                ["07"] = 308,   // Dark Brown
                ["08"] = 8,     // Dark Gray
                ["09"] = 85,    // Dark Purple (LDraw Medium Lilac)
                ["10"] = 320,   // Dark Red
                ["11"] = 28,    // Dark Tan
                ["12"] = 72,    // Dark Bluish Gray
                ["13"] = 92,    // Nougat
                ["14"] = 71,    // Light Bluish Gray
                ["15"] = 323,   // Light Aqua
                ["16"] = 6,     // Brown
                ["17"] = 7,     // Light Gray
                ["18"] = 27,    // Lime
                ["19"] = 70,    // Reddish Brown
                ["20"] = 330,   // Olive Green
                ["21"] = 297,   // Pearl Gold
                ["22"] = 4,     // Red
                ["23"] = 84,    // Medium Nougat
                ["24"] = 379,   // Sand Blue
                ["25"] = 378,   // Sand Green
                ["26"] = 19,    // Tan
                ["27"] = 15,    // White
                ["28"] = 1,     // Blue
                ["29"] = 212,   // Bright Light Blue
                ["30"] = 179,   // Flat Silver
                ["31"] = 2,     // Green
                ["32"] = 73,    // Medium Blue
                ["33"] = 30,    // Medium Lavender
                ["34"] = 25,    // Orange
                ["35"] = 288,   // Dark Green
                ["36"] = 5,     // Dark Pink
                ["37"] = 26,    // Magenta
                ["38"] = 191,   // Bright Light Orange
                ["39"] = 31,    // Lavender
                ["40"] = 326,   // Yellowish Green
                ["41"] = 484,   // Dark Orange
                ["42"] = 322,   // Medium Azure
                ["43"] = 29,    // Bright Pink
                ["44"] = 226,   // Bright Light Yellow
                ["45"] = 335,   // Sand Red
                ["46"] = 3,     // Dark Turquoise
                ["47"] = 148,   // Pearl Dark Gray
                ["48"] = 334,   // Chrome Gold
                ["49"] = 373,   // Sand Purple
                ["50"] = 383,   // Chrome Silver
                ["51"] = 64,    // Chrome Black
                ["52"] = 41,    // Trans-Medium Blue
                ["53"] = 10375, // Trans-Black
                ["54"] = 232,   // Sky Blue
                ["55"] = 22,    // Purple
                ["56"] = 142,   // Pearl Light Gold
                ["57"] = 110,   // Violet
                ["58"] = 89,    // Royal Blue
                ["59"] = 462,   // Medium Orange
                ["60"] = 353,   // Coral
                ["61"] = 329,   // Glow In The Dark White
                ["62"] = 69,    // Light Purple
                ["63"] = 368,   // Vibrant Yellow
                ["64"] = 37,    // Trans-Dark Pink
                ["65"] = 43,    // Trans-Light Blue
                ["66"] = 57,    // Trans-Orange
                ["67"] = 36,    // Trans-Red
                ["68"] = 46,    // Trans-Yellow
                ["69"] = 370,   // Medium Brown
                ["70"] = 371,   // Warm Tan
                ["71"] = 13,    // Pink
                ["72"] = 42,    // Trans-Neon Green
                ["73"] = 47,    // Trans-Clear
                ["74"] = 35,    // Trans-Bright Green
                ["75"] = 87,    // Pearl Titanium
                ["76"] = 402,   // Reddish Orange
                ["77"] = 129,   // Glitter Trans-Purple
                ["78"] = 422,   // Sienna Brown
                ["79"] = 135,   // Pearl Light Gray
                ["80"] = 423,   // Umber Brown
                ["81"] = 364,   // Opal Trans-Dark Pink
                ["82"] = 34,    // Trans-Green
                ["83"] = 431,   // Blue Violet
            };

        /// <summary>The LDraw color for a Rebrickable minifig code, or false when the code is unknown.</summary>
        public static bool TryGet(string minifigCode, out int ldrawColorCode)
            => Codes.TryGetValue(minifigCode ?? "", out ldrawColorCode);
    }
}
