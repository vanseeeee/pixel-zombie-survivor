using PixelZombieSurvivor.Core;
using PixelZombieSurvivor.Data;
using PixelZombieSurvivor.Economy;
using UnityEngine;

namespace PixelZombieSurvivor.Building
{
    /// <summary>Periodically drops collectible coins around itself.</summary>
    [RequireComponent(typeof(BuildingBase))]
    public sealed class MoneyGenerator : MonoBehaviour
    {
        [SerializeField] private float spawnRadius = 0.55f;

        private BuildingBase building;
        private GameDatabaseSO database;
        private float elapsed;

        private void Awake()
        {
            building = GetComponent<BuildingBase>();
            database = GameDatabaseSO.Load();
        }

        private void Update()
        {
            BuildingDataSO data = building != null ? building.Data : null;
            if (data == null || !building.Powered || data.BuildingType != BuildingType.MoneyGenerator || !building.IsAlive)
            {
                return;
            }

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.WaveActive)
                return;

            elapsed += Time.deltaTime;
            if (elapsed < data.GeneratorInterval)
            {
                return;
            }

            elapsed -= data.GeneratorInterval;
            GenerateCoins(data);
        }

        private void GenerateCoins(BuildingDataSO data)
        {
            if (database == null || database.CoinPrefab == null)
            {
                return;
            }

            int totalValue = Mathf.Max(1, data.GetGeneratorCoinAmount(building.Level)+4*Player.PlayerBuffs.Rank(Player.BuffType.Dividends));
            CoinBurst.Drop(database.CoinPrefab, transform.position, totalValue, data.GeneratorBurstSize, spawnRadius);
        }
    }
}
