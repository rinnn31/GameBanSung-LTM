using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;

namespace GunGunAZ.Utils {
    public class ReadyCounter {
        private readonly Dictionary<string, bool> _dicts = new();
        private readonly object _lock = new();

        private int _count;

        private readonly UniTaskCompletionSource _allReadyTcs = new();
        private readonly UniTaskCompletionSource _anyReadyTcs = new();

        public ReadyCounter(List<string> keys) {
            foreach (string key in keys) {
                _dicts.TryAdd(key, false);
            }

            _count = _dicts.Count;
        }

        public void MarkReady(string key) {
            lock (_lock) {
                if (!_dicts.ContainsKey(key) || _dicts[key]) return;

                _dicts[key] = true;
                _count--;

                _anyReadyTcs.TrySetResult();

                if (_count == 0) {
                    _allReadyTcs.TrySetResult();
                }
            }
        }

        public async UniTask WaitForAllReady(TimeSpan timeout) {
            if (_count == 0) return;

            using var cts = new CancellationTokenSource(timeout);

            try {
                await _allReadyTcs.Task.AttachExternalCancellation(cts.Token);
            }
            catch (OperationCanceledException) {
                await _anyReadyTcs.Task;
            }
        }
    }
}