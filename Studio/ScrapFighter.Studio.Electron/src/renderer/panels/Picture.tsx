import { useEffect, useState } from "react";

/** A picture that is drawn when it is first shown. `name` says what `draw` draws. */
export function Picture({ name, draw, className }: { name: string; draw: () => Promise<string> | undefined; className: string }) {
  const [shown, setShown] = useState<{ name: string; url: string }>();
  useEffect(() => {
    let current = true;
    void draw()?.then((url) => {
      if (current) setShown({ name, url });
    });
    return () => {
      current = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- `name` stands for `draw`, which is a new function every render.
  }, [name]);
  return (
    <span className={className}>
      {shown?.name === name && shown.url !== "" && <img src={shown.url} alt="" draggable={false} />}
    </span>
  );
}
