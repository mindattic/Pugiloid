import { useEffect, useMemo, useState } from "react";
import { host, type PlacedPart } from "./host";
import { PartStore } from "./scene/partMeshes";
import { Pictures } from "./scene/pictures";

/** Every fighter's part shapes, and pictures made from them. */
export interface Shop {
  readonly store: PartStore;
  readonly pictures: Pictures;
  readonly preview: (of: { fighter?: string; file?: string }) => Promise<readonly PlacedPart[]>;
}

/** Loads the shapes of every fighter once; undefined until they are all here. */
export function useShop(): Shop | undefined {
  const fighters = host.useHostState("studio.catalog")?.fighters;
  const { call: load } = host.useHostCall("studio.fighter.meshes");
  const { call: preview } = host.useHostCall("studio.preview");
  const [store, setStore] = useState<PartStore>();
  const names = fighters?.map((fighter) => fighter.name).join("\n");

  useEffect(() => {
    if (names === undefined) return;
    let current = true;
    const loading = new PartStore();
    void Promise.all(
      names.split("\n").map(async (fighter) => {
        const result = await load({ fighter });
        if (result) loading.add(fighter, result.meshes);
      }),
    ).then(() => {
      if (current) setStore(loading);
    });
    return () => {
      current = false;
    };
  }, [names, load]);

  return useMemo(
    () =>
      store && {
        store,
        pictures: new Pictures(store),
        preview: async ({ fighter, file }) =>
          (await preview({ fighter: fighter ?? null, file: file ?? null }))?.parts ?? [],
      },
    [store, preview],
  );
}
