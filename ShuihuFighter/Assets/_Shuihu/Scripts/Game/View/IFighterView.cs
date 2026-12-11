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
        public static IFighterView Create(Transform parent, string characterId, int player)
        {
            var rigged = RiggedFighterView.TryCreate(parent, characterId, player);
            return rigged != null ? rigged : FighterView.Create(parent, characterId, player);
        }
    }
}
