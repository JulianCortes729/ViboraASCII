using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Pinta los efectos de comer (<see cref="EatEffect"/>) encima del tablero y debajo del menú:
    /// los anillos, el bocado, la cabeza roja, la manzana que aparece y el contador del HUD.
    /// </summary>
    /// <remarks>
    /// 📖 Tarea 5 de docs/specs/recoleccion-de-manzanas.md. El efecto dice qué hay en cada celda o
    /// segmento; esta capa decide dónde se puede pintar. No guarda nada: con el efecto apagado, el
    /// tablero queda como lo dejó <see cref="BoardLayer"/>.
    /// 🔴GC No crea nada por cuadro.
    /// </remarks>
    public sealed class EatEffectLayer
    {
        private readonly AsciiPalette _palette;

        public EatEffectLayer(AsciiPalette palette)
            => _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));

        /// <param name="layer">Dónde quedó el nivel en el cuadro y dónde está el contador del HUD.</param>
        /// <param name="headVisible">false = la cabeza está apagada en su parpadeo: tampoco se ve roja.</param>
        public void Draw(AsciiCanvas canvas, EatEffect eat, IBoardView board, BoardLayer layer, bool headVisible)
        {
            bool hasFood = board.TryGetFood(out GridPos food);

            DrawRings(canvas, eat, board, layer, hasFood, food);

            if (hasFood && eat.FoodStage != EatFoodStage.Normal)
                Put(canvas, layer, food, eat.FoodStage == EatFoodStage.Seed ? CellKind.FoodSeed : CellKind.FoodSprout);

            DrawBites(canvas, eat, board, layer);

            if (eat.HeadFlashing && headVisible)
                Put(canvas, layer, board.SnakeHead, CellKind.EatHead);

            // 📖 Solo cambia el color: los números ya los escribió el HUD.
            if (eat.CounterFlashing && layer.HudCounterColumn >= 0)
            {
                for (int column = layer.HudCounterColumn; column < layer.HudCounterEnd; column++)
                    canvas.Put(column, 0, canvas.GlyphAt(column, 0), CellKind.MenuText);
            }
        }

        /// <summary>Los anillos van solo en el piso libre: nunca tapan la víbora ni la manzana.</summary>
        private void DrawRings(AsciiCanvas canvas, EatEffect eat, IBoardView board, BoardLayer layer, bool hasFood, GridPos food)
        {
            GridModel grid = board.Grid;

            // 🟡PERF Se recorre el piso con su lista precalculada, como la onda del final. Las
            //    paredes, el contorno y el negro de afuera no están en la lista: no hay que mirarlos.
            for (int i = 0; i < grid.WalkableCount; i++)
            {
                GridPos cell = grid.WalkableAt(i);
                EatRingCell ring = eat.RingAt(cell);

                if (ring == EatRingCell.None || board.SnakeOccupies(cell) || (hasFood && cell == food))
                    continue;

                Put(canvas, layer, cell, ring switch
                {
                    EatRingCell.Near => CellKind.EatRingNear,
                    EatRingCell.Mid => CellKind.EatRingMid,
                    _ => CellKind.EatRingFar,
                });
            }
        }

        private void DrawBites(AsciiCanvas canvas, EatEffect eat, IBoardView board, BoardLayer layer)
        {
            // 📖 Desde el 1: el 0 es la cabeza, que ya se tragó la manzana.
            for (int segment = 1; segment < board.SnakeLength; segment++)
            {
                EatBiteCell bite = eat.BiteAt(segment);

                if (bite != EatBiteCell.None)
                    Put(canvas, layer, board.SnakeSegment(segment), bite == EatBiteCell.Whole ? CellKind.Food : CellKind.EatDigest);
            }
        }

        private void Put(AsciiCanvas canvas, BoardLayer layer, GridPos cell, CellKind kind)
            => layer.PutLevelCell(canvas, cell, _palette.GlyphOf(kind), kind);
    }
}
