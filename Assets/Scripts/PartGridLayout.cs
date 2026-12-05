using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fits parts into a fixed panel using cells: large parts span multiple cells, page breaks keep the
/// caller's order, and a part too big for a page gets a page to itself and is fitted down.
/// </summary>
public static class PartGridLayout
{
    public class Placement<T>
    {
        public T item;
        public int column, row, columnSpan, rowSpan;
        public float scale; // preview scale after any fit-to-page reduction
    }

    public class Page<T>
    {
        public readonly List<Placement<T>> placements = new List<Placement<T>>();
    }

    /// <summary>The footprint to pack: width across the page and depth down it, in meters.</summary>
    public static Vector2 Footprint(BrickPartData part)
    {
        Bounds bounds = part.bodyBounds;
        return new Vector2(bounds.size.x, Mathf.Max(bounds.size.z, bounds.size.y));
    }

    /// <summary>
    /// Cell size that lets the given number of columns/rows fit in the available grid area.
    /// Rows include a fixed label band under each part.
    /// </summary>
    public static float CellSize(float availableWidth, float availableHeight, int columns, int rows)
    {
        float byWidth = availableWidth / Mathf.Max(1, columns);
        float byHeight = availableHeight / Mathf.Max(1, rows) - PartPickerSettings.LabelBandHeight;
        return Mathf.Max(0.025f, Mathf.Min(byWidth, byHeight));
    }

    public static List<Page<T>> Paginate<T>(IReadOnlyList<T> items, Func<T, Vector2> footprint,
                                           float previewScale, float cellSize, int columns, int rows)
    {
        var pages = new List<Page<T>>();
        if (items == null || items.Count == 0)
            return pages;

        columns = Mathf.Max(1, columns);
        rows = Mathf.Max(1, rows);
        cellSize = Mathf.Max(0.01f, cellSize);

        var page = new Page<T>();
        int x = 0, y = 0, rowHeight = 0;

        void NewPage()
        {
            if (page.placements.Count > 0)
                pages.Add(page);
            page = new Page<T>();
            x = 0;
            y = 0;
            rowHeight = 0;
        }

        foreach (T item in items)
        {
            Vector2 size = footprint(item) * previewScale;
            float width = Mathf.Max(size.x, 0.001f);
            float depth = Mathf.Max(size.y, 0.001f);

            int columnSpan = Mathf.Clamp(Mathf.RoundToInt(width / cellSize), 1, columns);
            int rowSpan = Mathf.Clamp(Mathf.RoundToInt(depth / cellSize), 1, rows);
            float fit = Mathf.Min(1f, columnSpan * cellSize / width, rowSpan * cellSize / depth);
            float scale = previewScale * Mathf.Clamp01(fit);

            // A part that cannot fit a page gets the page to itself, scaled down to fit.
            if (width > columns * cellSize || depth > rows * cellSize)
            {
                if (page.placements.Count > 0)
                    NewPage();
                page.placements.Add(new Placement<T>
                {
                    item = item,
                    column = 0,
                    row = 0,
                    columnSpan = columns,
                    rowSpan = rows,
                    scale = scale,
                });
                NewPage();
                continue;
            }

            // Move to the next row when this part no longer fits the current one.
            if (x + columnSpan > columns)
            {
                y += rowHeight;
                x = 0;
                rowHeight = 0;
            }
            // A taller part cannot share a row with shorter ones: leave the gap and start a new row.
            if (x > 0 && rowSpan > rowHeight)
            {
                y += rowHeight;
                x = 0;
                rowHeight = 0;
            }
            if (y + rowSpan > rows)
                NewPage();

            page.placements.Add(new Placement<T>
            {
                item = item,
                column = x,
                row = y,
                columnSpan = columnSpan,
                rowSpan = rowSpan,
                scale = scale,
            });
            x += columnSpan;
            rowHeight = Mathf.Max(rowHeight, rowSpan);
        }

        if (page.placements.Count > 0)
            pages.Add(page);
        return pages;
    }
}
