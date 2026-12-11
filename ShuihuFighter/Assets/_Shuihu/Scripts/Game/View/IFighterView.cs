using Shuihu.Core.Sim;
using UnityEngine;

namespace Shuihu.Game.View
{
    /// <summary>Anything that draws one fighter from simulation state (grey-box or rigged model).</summary>
    public interface IFighterView
    {
        void Render(FighterState f, bool jitter);

        void Flash(Color color, float seconds);
    }

    public static class FighterViews
    {
        /// <summary>The rigged model if one was imported for the character, otherwise the grey-box mannequin.</summary>
        /// <param name="alternate">Second copy of the same character (mirror match): use the alternate colours.</param>
        public static IFighterView Create(Transform parent, string characterId, int player, bool alternate = false)
        {
            var rigged = RiggedFighterView.TryCreate(parent, characterId, player, alternate);
            return rigged != null ? rigged : FighterView.Create(parent, characterId, player);
        }
    }
}
