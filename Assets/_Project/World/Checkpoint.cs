using ProjectX.Core;
using UnityEngine;

namespace ProjectX.World
{
    /// <summary>
    /// A place the run resumes from: fire altar, chariot standard, ring gate.
    /// Lights the first time the hero comes close, saves, and restores health and stamina.
    /// </summary>
    public sealed class Checkpoint : MonoBehaviour
    {
        public string id;
        public Transform spawnPoint;
        public float radius = 3.5f;
        public GameObject litVisual;

        bool lit;

        public bool IsLit => lit;

        void Start()
        {
            // The checkpoint the run was loaded from is already lit, so it does not fire again on respawn.
            if (Services.TryGet<SaveSystem>(out var save) && save.Data.sceneName == gameObject.scene.name &&
                save.Data.checkpointId == id)
                lit = true;
            if (litVisual != null) litVisual.SetActive(lit);
        }

        void Update()
        {
            if (lit || !Services.TryGet<GameManager>(out var game)) return;
            var player = game.Player;
            if (player == null || player.Health.IsDead) return;
            if ((player.transform.position - transform.position).sqrMagnitude > radius * radius) return;

            lit = true;
            if (litVisual != null) litVisual.SetActive(true);
            game.Save.SetCheckpoint(gameObject.scene.name, id);
            player.Health.Heal(player.Health.Max);
            player.Stamina.Refill();
            if (Services.TryGet<AudioService>(out var audio)) audio.Play(Sfx.Bell, 0.8f);
            EventBus.Publish(new ToastEvent { Text = Loc.T("toast.checkpoint"), Seconds = 3f });
        }
    }
}
