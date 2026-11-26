using System.Collections.Generic;
using UnityEngine;

namespace SafeZoneVR
{
    public class StepCompleteOnOpenings : StepValidatorBase
    {
        [SerializeField] List<ToggleOpening> m_Openings = new List<ToggleOpening>();
        [SerializeField] bool m_TargetOpen = true;
        [Tooltip("Opcional: só conclui depois que o jogador (cabeça ou pés) esteve neste collider (ex.: quintal da frente).")]
        [SerializeField] Collider m_RequirePlayerInZone;
        [SerializeField] float m_CheckInterval = 0.25f;

        // Alguma abertura já mudou de estado: evita concluir só porque ela começou no estado-alvo.
        bool m_Interacted;
        // O jogador já esteve na zona exigida. Fica marcado para valer fechar a porta de
        // qualquer posição (do batente, de dentro, pelo raio), antes ou depois de chegar à zona.
        bool m_PlayerVisitedZone;
        float m_NextCheck;

        public List<ToggleOpening> openings => m_Openings;
        public bool targetOpen { get => m_TargetOpen; set => m_TargetOpen = value; }
        public Collider requirePlayerInZone { get => m_RequirePlayerInZone; set => m_RequirePlayerInZone = value; }

        void OnEnable()  { foreach (var o in m_Openings) if (o != null) o.onStateChanged.AddListener(OnChanged); }
        void OnDisable() { foreach (var o in m_Openings) if (o != null) o.onStateChanged.RemoveListener(OnChanged); }

        void OnChanged(bool _)
        {
            m_Interacted = true;
            Evaluate();
        }

        // Só o evento não basta: no óculos a porta costuma ser fechada com a cabeça fora
        // da zona (no batente), e o evento se perdia. Conferindo periodicamente, o passo
        // conclui assim que o jogador estiver na zona com a porta já fechada.
        void Update()
        {
            if (m_Completed || m_RequirePlayerInZone == null || Time.time < m_NextCheck)
                return;
            m_NextCheck = Time.time + m_CheckInterval;
            Evaluate();
        }

        void Evaluate()
        {
            if (m_Completed) return;

            if (m_RequirePlayerInZone != null)
            {
                if (!m_PlayerVisitedZone && PlayerInZone())
                    m_PlayerVisitedZone = true;
                if (!m_PlayerVisitedZone)
                    return;
            }

            if (!m_Interacted) return;

            var ok = 0;
            foreach (var o in m_Openings) if (o != null && o.isOpen == m_TargetOpen) ok++;
            if (m_Openings.Count > 1) ReportProgress(ok, m_Openings.Count);
            if (ok >= m_Openings.Count) Complete();
        }

        bool PlayerInZone()
        {
            var zone = m_RequirePlayerInZone.bounds;
            if (PlayerLocator.TryGetHeadPosition(out var head) && zone.Contains(head))
                return true;
            return PlayerLocator.TryGetFeetPosition(out var feet) && zone.Contains(feet + Vector3.up * 0.2f);
        }
    }
}
