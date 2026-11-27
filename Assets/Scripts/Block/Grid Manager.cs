using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using DG.Tweening;

public class GridManager : MonoBehaviour
{
    public int H = 2;          // 列
    public int V = 2;          // 行（行 0 = 最下面）
    public float Gap;
    public float Offset;
    public RectTransform BrickPrefab;
    public Block_SO block_SO;

    private ObjectPool<RectTransform> BrickPool;
    private Grid[,] Grids;                                     // [列, 行]
    private Dictionary<BlockType, List<Block>> GridDic;
    private float Width, Height;

    void Awake()
    {
        BrickPool = new ObjectPool<RectTransform>(
            GetBrick, OnGetBrick, RemoveBrick, DestroyBrick,
            defaultCapacity: Mathf.Max(1, H * V),
            maxSize: Mathf.Max(2, H * V * 2));

        GridDic = new Dictionary<BlockType, List<Block>>();
        InitGridDic();

        Grids = new Grid[H, V];
        SetGrids();
        Create();
    }
    void OnEnable()
    {
        EventHandler.RemoveBlock += RemoveBlock;
        EventHandler.Attack += Attack;
    }
    void OnDisable()
    {
        EventHandler.RemoveBlock -= RemoveBlock;
        EventHandler.Attack -= Attack;
    }

    // ---------- 初始化 ----------
    void InitGridDic()
    {
        foreach (BlockType t in EnumCache<BlockType>.Values)
            GridDic[t] = new List<Block>();
    }

    void SetGrids()
    {
        Width = BrickPrefab.rect.width;
        Height = BrickPrefab.rect.height;

        float h = 0, v = 0;
        float OffsetX = (Width + Gap) * V / 2f;
        float OffsetY = (Height + Gap) * H / 2f;

        for (int i = 0; i < H; i++)
        {
            for (int j = 0; j < V; j++)
            {
                Grids[i, j] = new Grid
                {
                    Pos = new Vector3(h + OffsetX, v - OffsetY + Offset)
                };
                v += Width + Gap;
            }
            h -= Height + Gap;
            v = 0;
        }
    }

    void Create()
    {
        for (int col = 0; col < H; col++)
        {
            for (int row = 0; row < V; row++)
            {
                var cell = Grids[col, row];
                var rt = BrickPool.Get();          // OnGetBrick 负责 Init + 注册
                cell.Block = rt.GetComponent<Block>();
                rt.anchoredPosition = cell.Pos;
            }
        }
    }

    // ---------- 对象池 ----------
    private RectTransform GetBrick()
    {
        // 只创建，不做任何初始化
        return Instantiate(BrickPrefab, transform).GetComponent<RectTransform>();
    }

    private void OnGetBrick(RectTransform obj)
    {
        obj.gameObject.SetActive(true);

        var block = obj.GetComponent<Block>();
        int hp = UnityEngine.Random.Range(1, 10);
        var data = block_SO.blockDatas[
            UnityEngine.Random.Range(0, block_SO.blockDatas.Count)];

        block.Init(hp, data);     // 先定数据
        AddGridDic(block);        // 再按类型注册（只在这注册一次）
    }

    private void RemoveBrick(RectTransform obj)
    {
        var block = obj.GetComponent<Block>();
        RemoveGridDic(block);     // 先按当前类型注销
        obj.gameObject.SetActive(false);
    }

    private void DestroyBrick(RectTransform obj) => Destroy(obj);

    // ---------- 字典 ----------
    void AddGridDic(Block block)
    {
        if (block == null || block.Data == null) return;
        if (!GridDic.TryGetValue(block.Data.type, out var list))
            GridDic[block.Data.type] = list = new List<Block>();

        if (!list.Contains(block)) list.Add(block);
    }

    void RemoveGridDic(Block block)
    {
        if (block == null || block.Data == null) return;
        if (GridDic.TryGetValue(block.Data.type, out var list))
            list.Remove(block);
    }

    // ---------- 攻击 ----------
    void Attack(BlockType type, int data)
    {
        if (!GridDic.TryGetValue(type, out var list)) return;

        for (int i = 0; i < data; i++)
        {
            list.RemoveAll(b => b == null || !b.gameObject.activeSelf);
            if (list.Count == 0) return;

            list[UnityEngine.Random.Range(0, list.Count)].Damage();
        }
    }

    // ---------- 消除 / 掉落 / 补块 ----------
    private void RemoveBlock(Block card)
    {
        if (card == null || !card.gameObject.activeSelf) return;

        var cell = FindGridOf(card);
        if (cell != null) cell.Block = null;

        var rt = (RectTransform)card.transform;
        rt.DOKill();
        BrickPool.Release(rt);      // RemoveBrick 会注销字典

        ApplyGravity();
        Refill();
    }

    public void ApplyGravity()
    {
        for (int col = 0; col < H; col++)
        {
            int write = 0;
            for (int row = 0; row < V; row++)
            {
                var from = Grids[col, row];
                if (from.IsEmpty) continue;

                if (write != row)
                {
                    var to = Grids[col, write];
                    var b = from.Block;

                    from.Block = null;
                    to.Block = b;

                    var rt = (RectTransform)b.transform;
                    rt.DOKill();
                    rt.DOAnchorPos((Vector2)to.Pos, 0.25f).SetEase(Ease.OutQuad);
                }
                write++;
            }
        }
    }

    public void Refill()
    {
        for (int col = 0; col < H; col++)
        {
            for (int row = 0; row < V; row++)
            {
                var cell = Grids[col, row];
                if (!cell.IsEmpty) continue;

                var rt = BrickPool.Get();
                cell.Block = rt.GetComponent<Block>();

                rt.DOKill();
                rt.anchoredPosition = new Vector2(cell.Pos.x, cell.Pos.y + Height + Gap);
                rt.DOAnchorPos((Vector2)cell.Pos, 0.3f).SetEase(Ease.OutQuad);
            }
        }
    }

    private Grid FindGridOf(Block block)
    {
        for (int c = 0; c < H; c++)
            for (int r = 0; r < V; r++)
                if (Grids[c, r].Block == block) return Grids[c, r];
        return null;
    }


    // ---------- 内部类型 ----------
    class Grid
    {
        public Vector3 Pos;
        public Block Block;
        public bool IsEmpty => Block == null;
    }

    public static class EnumCache<T> where T : Enum
    {
        public static readonly T[] Values = (T[])Enum.GetValues(typeof(T));
    }
}