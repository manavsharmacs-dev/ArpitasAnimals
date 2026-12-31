// Run by the site build: swaps site/ArpitasAnimals.exe for a copy only the password opens.
// node tools/lock_download.mjs <folder>, with the password in DOWNLOAD_PASSWORD.
import { readFileSync, rmSync, writeFileSync } from "node:fs";
import { webcrypto as crypto } from "node:crypto";
import { runInNewContext } from "node:vm";

const site = process.argv[2] ?? "site";
const password = (process.env.DOWNLOAD_PASSWORD ?? "").trim();
// Without it, stop: the page that is already up stays, and the app is never published unlocked.
if (password.length < 8) throw new Error("Set the DOWNLOAD_PASSWORD secret (8 characters or more).");

const app = readFileSync(`${site}/ArpitasAnimals.exe`);
const salt = crypto.getRandomValues(new Uint8Array(16)), iv = crypto.getRandomValues(new Uint8Array(12));
const base = await crypto.subtle.importKey("raw", new TextEncoder().encode(password), "PBKDF2", false, ["deriveKey"]);
const key = await crypto.subtle.deriveKey({ name: "PBKDF2", hash: "SHA-256", salt, iterations: 600000 }, base, { name: "AES-GCM", length: 256 }, false, ["encrypt"]);
const locked = Buffer.concat([salt, iv, Buffer.from(await crypto.subtle.encrypt({ name: "AES-GCM", iv }, key, app))]);

// Check it with the page's own code before the original goes.
const page = { crypto, TextEncoder, Uint8Array };
runInNewContext(readFileSync(`${site}/unlock.js`, "utf8"), page);
if (!Buffer.from(await page.unlock(locked, password)).equals(app)) throw new Error("The locked copy does not open.");
if (await page.unlock(locked, password + "x").then(() => true, () => false)) throw new Error("A wrong password opened it.");

writeFileSync(`${site}/ArpitasAnimals.locked`, locked);
rmSync(`${site}/ArpitasAnimals.exe`);
console.log(`Locked ${app.length} bytes.`);
