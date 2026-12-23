using System;
using System.Runtime.CompilerServices;
using Il2Cpp;
using Il2CppInterop.Runtime.Attributes;
using Il2CppSystem.Collections.Generic;
using PlantsPlus.Plants;
using UnityEngine;

namespace PlantsPlus.Core;

public sealed class SquashMeNotImpact : MonoBehaviour
{
	private Plant? source;

	private Board? board;

	private int column;

	private int row;

	private int ticks;

	private float clock;

	internal bool Holding
	{
		get
		{
			if (ticks > 0 && board != null)
			{
				return board == Board.Instance;
			}
			return false;
		}
	}

	public SquashMeNotImpact(IntPtr pointer)
		: base(pointer)
	{
	}

	[HideFromIl2Cpp]
	internal void Begin(Plant plant)
	{
		if (source != null)
			return;
		source = plant;
		board = Board.Instance;
		column = Lawnf.GetColumnFromX(plant.transform.position.x);
		row = plant.thePlantRow;
		ticks = Mathf.RoundToInt(10f);
	}

	public void Update()
	{
		TickImpact();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[HideFromIl2Cpp]
	private void TickImpact()
	{
		if (!Holding || source == null || source!.dying || GameAPP.theGameStatus != GameStatus.InGame)
			return;
		clock += Time.deltaTime;
		while (ticks > 0 && clock >= 0.2f)
		{
			clock -= 0.2f;
			ticks--;
			DamageNearby();
		}
		if (ticks == 0)
			FinishImpact();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[HideFromIl2Cpp]
	private void DamageNearby()
	{
		Plant? plant = source;
		if (plant == null || plant.dying)
		{
			return;
		}
		List<Zombie> allZombies = Lawnf.GetAllZombies(false);
		for (int num = (allZombies?.Count ?? 0) - 1; num >= 0; num--)
		{
			if (num < allZombies!.Count)
			{
				Zombie target = allZombies[num];
				if (InImpactArea(target))
				{
					NativeFourPlantDamage.Apply(target, plant, 20);
				}
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[HideFromIl2Cpp]
	private bool InImpactArea(Zombie target)
	{
		if (target != null && target.Alive && !target.isMindControlled && Math.Abs(target.theZombieRow - row) <= 1)
		{
			return Math.Abs(Lawnf.GetColumnFromX(target.ColliderCenter.x) - column) <= 1;
		}
		return false;
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[HideFromIl2Cpp]
	private void FinishImpact()
	{
		if (source != null && !source!.dying)
		{
			source.Die();
		}
	}
}
