using System;
using Vibora.Core;

namespace Vibora.Presentation
{
    /// <summary>
    /// Pinta los efectos de comer (<see cref="EatEffect"/>) encima del tablero y debajo del menú:
    /// los anillos, el bocado, la cabeza roja, la manzana que aparece y el contador del HUD.
    /// </summary>
    /// <remarks>
    /// 📖 docs/specs/recoleccion-de-manzanas.md. El efecto dice con qué fuerza se ve cada cosa; esta
    /// capa decide dónde se puede pintar y convierte la fuerza en un tono (<see cref="ColorRamp"/>) y
    /// un glifo. No guarda nada: con el efecto apagado, el tablero queda como lo dejó <see cref="BoardLayer"/>.
    /// 🔴GC No crea nada por cuadro.
    /// </remarks>
    public sealed class EatEffectLayer
    {
        // 📖 Los tercios de la fuerza, igual que los colores del degradé: cada glifo con el suyo.
        private const float NearHeat = 2f / 3f;
        private const float MidHeat = 1f / 3f;

        // 📖 Alrededor del contador mientras destella, en los dos espacios que ya tiene: [5/9].
        //    No sirve '<': en el texto de TMP abre una etiqueta.
        private const char CounterOpenGlyph = '[';
        private const char CounterCloseGlyph = ']';

        private readonly AsciiPalette _palette;

        public EatEffectLayer(AsciiPalette palette)
            => _palette = palette != null ? palette : throw new ArgumentNullException(nameof(palette));

        /// <param name="layer">Dónde quedó el nivel en el cuadro y dónde está el contador del HUD.</param>
        /// <param name="headVisible">false = la cabeza está apagada en su parpadeo: tampoco se ve roja.</param>
        public void Draw(AsciiCanvas canvas, EatEffect eat, IBoardView board, BoardLayer layer, bool headVisible)
        {
            bool hasFood = board.TryGetFood(out GridPos food);

            DrawRings(canvas, eat, board, layer, hasFood, food);

            if (hasFood)
                DrawNewFood(canvas, eat, layer, food);

            DrawBites(canvas, eat, board, layer);

            float headFlash = eat.HeadFlash;

            if (headFlash > 0f && headVisible)
                layer.PutLevelCell(canvas, board.SnakeHead, _palette.GlyphOf(CellKind.EatHead), AsciiPalette.Shade(ColorRamp.EatHead, headFlash));

            // 📖 Al perder, el cartel del HUD ya dice otra cosa: no se celebra el contador.
            if (eat.CounterFlash > 0f && layer.HudCounterColumn >= 0 && !board.IsOver)
                DrawCounter(canvas, eat.CounterFlash, layer);
        }

        /// <summary>El texto y el número ya los escribió el HUD: se tiñen, y el número gana dos marcas.</summary>
        private static void DrawCounter(AsciiCanvas canvas, float flash, BoardLayer layer)
        {
            CellKind shade = AsciiPalette.Shade(ColorRamp.Counter, flash);

            for (int column = layer.HudStateColumn; column < layer.HudCounterEnd; column++)
                canvas.Put(column, 0, canvas.GlyphAt(column, 0), shade);

            canvas.Put(layer.HudCounterColumn - 1, 0, CounterOpenGlyph, shade);
            canvas.Put(layer.HudCounterEnd, 0, CounterCloseGlyph, shade);
        }

        private void DrawNewFood(AsciiCanvas canvas, EatEffect eat, BoardLayer layer, GridPos food)
        {
            if (eat.FoodStage != EatFoodStage.Normal)
            {
                CellKind stage = eat.FoodStage == EatFoodStage.Seed ? CellKind.FoodSeed : CellKind.FoodSprout;
                layer.PutLevelCell(canvas, food, _palette.GlyphOf(stage), stage);
                return;
            }

            float flash = eat.FoodFlash;

            if (flash > 0f)
                layer.PutLevelCell(canvas, food, _palette.GlyphOf(CellKind.Food), AsciiPalette.Shade(ColorRamp.NewFood, flash));
        }

        /// <summary>
        /// Los anillos que se abren donde se comió y el que se cierra sobre la manzana nueva. Van solo
        /// en el piso libre: nunca tapan la víbora ni la manzana.
        /// </summary>
        private void DrawRings(AsciiCanvas canvas, EatEffect eat, IBoardView board, BoardLayer layer, bool hasFood, GridPos food)
        {
            GridModel grid = board.Grid;

            // 🟡PERF Se recorre el piso con su lista precalculada, como la onda del final. Las
            //    paredes, el contorno y el negro de afuera no están en la lista: no hay que mirarlos.
            for (int i = 0; i < grid.WalkableCount; i++)
            {
                GridPos cell = grid.WalkableAt(i);
                float eatHeat = eat.RingAt(cell);
                float foodHeat = hasFood ? eat.FoodRingAt(Math.Abs(cell.X - food.X) + Math.Abs(cell.Y - food.Y)) : 0f;
                float heat = Math.Max(eatHeat, foodHeat);

                if (heat <= 0f || board.SnakeOccupies(cell) || (hasFood && cell == food))
                    continue;

                // 📖 Donde se cruzan los dos anillos se ve el más fuerte, con sus colores.
                bool isFoodRing = foodHeat > eatHeat;
                CellKind kind = isFoodRing
                    ? RingKind(heat, CellKind.FoodRingNear, CellKind.FoodRingMid, CellKind.FoodRingFar)
                    : RingKind(heat, CellKind.EatRingNear, CellKind.EatRingMid, CellKind.EatRingFar);

                layer.PutLevelCell(canvas, cell, _palette.GlyphOf(kind), AsciiPalette.Shade(isFoodRing ? ColorRamp.FoodRing : ColorRamp.EatRing, heat));
            }
        }

        private static CellKind RingKind(float heat, CellKind near, CellKind mid, CellKind far)
        {
            if (heat > NearHeat)
                return near;

            return heat > MidHeat ? mid : far;
        }

        private void DrawBites(AsciiCanvas canvas, EatEffect eat, IBoardView board, BoardLayer layer)
        {
            // 📖 Desde el 1: el 0 es la cabeza, que ya se tragó la manzana.
            for (int segment = 1; segment < board.SnakeLength; segment++)
            {
                float strength = eat.BiteAt(segment, out bool digested);

                if (strength <= 0f)
                    continue;

                // 📖 El glifo va en el segmento donde está más de la mitad del bocado; el vecino
                //    solo toma color. Con los dos glifos se verían dos manzanas.
                CellKind bite = digested ? CellKind.EatDigest : CellKind.Food;
                CellKind glyph = strength > 0.5f ? bite : CellKind.SnakeBody;
                ColorRamp ramp = digested ? ColorRamp.BiteDigested : ColorRamp.BiteWhole;

                layer.PutLevelCell(canvas, board.SnakeSegment(segment), _palette.GlyphOf(glyph), AsciiPalette.Shade(ramp, strength));
            }
        }
    }
}
