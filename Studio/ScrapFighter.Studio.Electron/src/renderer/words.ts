/** The game's capitals, for reading: "VERY TOUGH" is "Very tough". */
export function sentence(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1).toLowerCase();
}

/** "LIKE FURNACE" is "like FURNACE", "HARDER THAN SOVEREIGN" is "harder than SOVEREIGN": the fighter keeps its capitals. */
export function likeness(about: string): string {
  const at = about.lastIndexOf(" ") + 1;
  return about.slice(0, at).toLowerCase() + about.slice(at);
}
