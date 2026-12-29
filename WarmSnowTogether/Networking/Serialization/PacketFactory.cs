using System;
using System.Collections.Generic;
using WarmSnowTogether.Networking.Packets;
using WarmSnowTogether.Networking.Interfaces;
using WarmSnowTogether.Networking.Enums;
using Logger = WarmSnowTogether.Systems.Logging.Logger;

namespace WarmSnowTogether.Networking.Serialization
{
  // [WST NetSync v1] packet type -> factory registry.
  // [WST Loot Sync v1] 追加 LootSpawn / LootConsumed。
  public static class PacketFactory
  {
    private static readonly Dictionary<PacketType, Func<INetworkPacket>> _packetFactories = new Dictionary<PacketType, Func<INetworkPacket>>
        {
            { PacketType.PlayerPosition, () => new PlayerPositionPacket() },
            { PacketType.ConnectionRequest, () => new ConnectionRequestPacket() },
            { PacketType.ConnectionAccepted, () => new ConnectionAcceptedPacket() },
            { PacketType.Disconnect, () => new DisconnectPacket() },
            { PacketType.ConnectionRejected, () => new ConnectionRejectedPacket() },
            { PacketType.PlayerJoin, () => new PlayerJoinPacket() },
            { PacketType.PlayerLeave, () => new PlayerLeavePacket() },
            { PacketType.RoomChange, () => new RoomChangePacket() },
            { PacketType.EnemySpawn, () => new EnemySpawnPacket() },
            { PacketType.EnemyState, () => new EnemyStatePacket() },
            { PacketType.EnemyDeath, () => new EnemyDeathPacket() },
            { PacketType.WorldState, () => new WorldStatePacket() },
            { PacketType.PlayerState, () => new PlayerStatePacket() },
            { PacketType.LoadingState, () => new LoadingStatePacket() },
            // [WST NetSync v1] host-authority packets
            { PacketType.SceneSync, () => new SceneSyncPacket() },
            { PacketType.DamageRequest, () => new DamageRequestPacket() },
            { PacketType.SnapshotRequest, () => new SnapshotRequestPacket() },
            // [WST Loot Sync v1] host-authoritative loot packets
            { PacketType.LootSpawn, () => new LootSpawnPacket() },
            { PacketType.LootConsumed, () => new LootConsumedPacket() },
        };

    public static INetworkPacket Create(PacketType type)
    {
      if (_packetFactories.TryGetValue(type, out Func<INetworkPacket> factory))
      {
        try
        {
          return factory();
        }
        catch (Exception ex)
        {
          // 构造失败日志
          Logger.LogError($"[PacketFactory] 创建数据包失败，类型:{type}，{ex.Message}");
        }
      }
      return null;
    }
  }
}
