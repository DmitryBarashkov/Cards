using System.Collections.Generic;
using DG.Tweening;

namespace Cards.Services
{
    public sealed class AnimationService
    {
        private readonly List<Sequence> _playingSequences = new List<Sequence>();

        public void AddSequence(Sequence sequence)
        {
            _playingSequences.Add(sequence);
        }

        public void CompleteAllSequences()
        {
            if (_playingSequences.Count == 0)
                return;

            foreach (var sequence in _playingSequences)
                sequence.Complete();
        }
    }
}