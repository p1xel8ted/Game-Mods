const path = require('path');
const os = require('os');
const fsSync = require('fs');
const { fs, util, log, selectors, actions } = require('vortex-api');

const STEAM_ID = '599140';
const GOG_ID = '1780408621';
const GAME_ID = 'graveyardkeeper';

const BEPINEX_MOD_ID = '79';
const BEPINEX_PAGE_URL = `https://www.nexusmods.com/${GAME_ID}/mods/${BEPINEX_MOD_ID}`;

const BEPINEX_VARIANTS = {
  64: {
    fileId: '1393',
    archive: 'BepInEx_win_x64_5.4.23.6_GraveyardKeeper.zip',
    label: '64-bit',
  },
  32: {
    fileId: '1392',
    archive: 'BepInEx_win_x86_5.4.23.6_GraveyardKeeper.zip',
    label: '32-bit',
  },
};

function variantNxmUrl(bitness) {
  return `nxm://${GAME_ID}/mods/${BEPINEX_MOD_ID}/files/${BEPINEX_VARIANTS[bitness].fileId}`;
}

const BEPINEX_PACK_MODTYPE = 'bepinex-pack-gyk';
const BEPINEX_PLUGIN_MODTYPE = 'bepinex-plugin-gyk';
const BEPINEX_PATCHER_MODTYPE = 'bepinex-patcher-gyk';
const GYK_SAVE_MODTYPE = 'gyk-save';
const GYK_RESOURCES_MODTYPE = 'gyk-resources';

const SETTINGS_FILE_NAME = 'gyk-extension-settings.json';

function getSettingsFilePath() {
  return path.join(util.getVortexPath('userData'), SETTINGS_FILE_NAME);
}

function readExtensionSettings() {
  try {
    return JSON.parse(fsSync.readFileSync(getSettingsFilePath(), 'utf8'));
  } catch (err) {
    if (err && err.code !== 'ENOENT') {
      log('warn', `Could not read GYK extension settings: ${err.message}`);
    }
    return {};
  }
}

function writeExtensionSettings(settings) {
  fsSync.writeFileSync(getSettingsFilePath(), JSON.stringify(settings, null, 2), 'utf8');
}

function isExtraModTypesEnabled() {
  return readExtensionSettings().extraModTypesEnabled === true;
}

function getSelectedStore() {
  const value = readExtensionSettings().selectedStore;
  return (value === 'steam' || value === 'gog') ? value : undefined;
}

function setSelectedStore(value) {
  const current = readExtensionSettings();
  writeExtensionSettings({ ...current, selectedStore: value });
}

async function requiresLauncher(gamePath, store) {
  if (store === 'steam') {
    return {
      launcher: 'steam',
      addInfo: {
        appId: STEAM_ID,
        parameters: [],
        launchType: 'gamestore',
      },
    };
  }
  return undefined;
}

function discoveredStoreFor(api) {
  return util.getSafe(api.getState(), ['settings', 'gameMode', 'discovered', GAME_ID, 'store'], undefined);
}

function postRestartNotification(api, message, type = 'info') {
  api.sendNotification({
    id: `${GAME_ID}-restart-needed`,
    type,
    title: 'Restart Vortex to apply',
    message,
    displayMS: type === 'warning' ? 20000 : 12000,
  });
}

async function ensureBepInExDirs(gamePath) {
  if (!gamePath) {
    return;
  }
  const dirs = [
    path.join(gamePath, 'BepInEx', 'plugins'),
    path.join(gamePath, 'BepInEx', 'patchers'),
  ];
  await Promise.all(dirs.map(dir =>
    fs.ensureDirWritableAsync(dir)
      .then(() => log('info', `Directory verified/created: ${dir}`))
      .catch(err => log('warn', `Could not create ${dir}: ${err && err.message}`))
  ));
}

async function findGame(api) {
  const [steam, gog] = await Promise.all([
    util.GameStoreHelper.findByAppId([STEAM_ID]).catch(() => null),
    util.GameStoreHelper.findByAppId([GOG_ID]).catch(() => null),
  ]);

  if (steam && gog) {
    const previouslyChosen = getSelectedStore();
    if (previouslyChosen === 'steam') {
      log('info', `Using previously chosen Steam install at ${steam.gamePath}`);
      await ensureBepInExDirs(steam.gamePath);
      return { gamePath: steam.gamePath, gameStoreId: 'steam' };
    }
    if (previouslyChosen === 'gog') {
      log('info', `Using previously chosen GOG install at ${gog.gamePath}`);
      await ensureBepInExDirs(gog.gamePath);
      return { gamePath: gog.gamePath, gameStoreId: 'gog' };
    }

    if (api && typeof api.showDialog === 'function') {
      log('info', 'Both Steam and GOG installs detected; prompting user to choose.');
      const result = await api.showDialog('question',
        'Choose Graveyard Keeper install',
        {
          text: 'Both Steam and GOG installs of Graveyard Keeper were detected. Pick the one you want Vortex to manage.',
          message: `Steam: ${steam.gamePath}\nGOG:   ${gog.gamePath}`,
        },
        [
          { label: 'Steam' },
          { label: 'GOG' },
          { label: 'Cancel' },
        ]);
      if (result.action === 'Steam') {
        log('info', `User chose Steam install at ${steam.gamePath}`);
        setSelectedStore('steam');
        await ensureBepInExDirs(steam.gamePath);
        return { gamePath: steam.gamePath, gameStoreId: 'steam' };
      }
      if (result.action === 'GOG') {
        log('info', `User chose GOG install at ${gog.gamePath}`);
        setSelectedStore('gog');
        await ensureBepInExDirs(gog.gamePath);
        return { gamePath: gog.gamePath, gameStoreId: 'gog' };
      }
      throw new Error('Graveyard Keeper store selection was cancelled.');
    }
  }

  if (steam) {
    log('info', `Found Steam install at ${steam.gamePath}`);
    setSelectedStore('steam');
    await ensureBepInExDirs(steam.gamePath);
    return { gamePath: steam.gamePath, gameStoreId: 'steam' };
  }
  if (gog) {
    log('info', `Found GOG install at ${gog.gamePath}`);
    setSelectedStore('gog');
    await ensureBepInExDirs(gog.gamePath);
    return { gamePath: gog.gamePath, gameStoreId: 'gog' };
  }

  const byName = await util.GameStoreHelper.findByName('Graveyard Keeper').catch((err) => {
    log('debug', `findByName fallback failed: ${err && err.message}`);
    return null;
  });
  if (byName && byName.gamePath && (byName.gameStoreId === 'steam' || byName.gameStoreId === 'gog')) {
    log('info', `Found by name at ${byName.gamePath} (store: ${byName.gameStoreId})`);
    setSelectedStore(byName.gameStoreId);
    await ensureBepInExDirs(byName.gamePath);
    return { gamePath: byName.gamePath, gameStoreId: byName.gameStoreId };
  }

  throw new Error('Graveyard Keeper not found via Steam or GOG.');
}

function setup(discovery) {
  const bepinexPath = path.join(discovery.path, 'BepInEx');
  const requiredDirs = [
    path.join(bepinexPath, 'plugins'),
    path.join(bepinexPath, 'patchers'),
  ];

  return Promise.all(requiredDirs.map(dir =>
    fs.ensureDirWritableAsync(dir)
      .then(() => log('info', `Directory verified/created: ${dir}`))
      .catch(err => {
        log('error', `Failed to set up directory ${dir}: ${err.message}`);
        log('error', err.stack || err);
        throw err;
      })
  ));
}

function isPackArchive(files) {
  const hasDoorstop = files.some(f => /^winhttp\.dll$/i.test(path.basename(f)));
  const hasCore = files.some(f => /^BepInEx[\\\/]core[\\\/].+\.dll$/i.test(f));
  return hasDoorstop && hasCore;
}

function testBepInExPack(files, gameId) {
  if (gameId !== GAME_ID) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  return Promise.resolve({ supported: isPackArchive(files), requiredFiles: [] });
}

function installBepInExPack(files) {
  const instructions = files
    .filter(f => !f.endsWith(path.sep))
    .map(f => ({ type: 'copy', source: f, destination: f }));
  instructions.push({ type: 'setmodtype', value: BEPINEX_PACK_MODTYPE });
  instructions.push({ type: 'attribute', key: 'customFileName', value: 'BepInEx Pack' });
  return Promise.resolve({ instructions });
}

const FRAMEWORK_DLL_RX = /^(0Harmony|BepInEx(\..+)?|HarmonyX|Mono\.Cecil.*|Newtonsoft\.Json|System\..+|MonoMod\..+)\.dll$/i;

function stripBepInExPrefix(file, kind) {
  const patterns = kind === 'patcher'
    ? [/^BepInEx[\\\/]patchers[\\\/](.*)/i, /^patchers[\\\/](.*)/i]
    : [/^BepInEx[\\\/]plugins[\\\/](.*)/i, /^plugins[\\\/](.*)/i];
  for (const rx of patterns) {
    const m = file.match(rx);
    if (m) {
      return m[1];
    }
  }
  return file;
}

function pickWrapName(strippedPaths, destinationPath) {
  const dlls = strippedPaths.filter(f => /\.dll$/i.test(f));
  const nonFramework = dlls.filter(f => !FRAMEWORK_DLL_RX.test(path.basename(f)));
  const chosen = nonFramework[0] || dlls[0];
  if (chosen) {
    return path.basename(chosen, path.extname(chosen));
  }
  return path.basename(destinationPath);
}

function buildWrappedInstructions(files, destinationPath, kind, modType) {
  const nonFolder = files.filter(f => !f.endsWith(path.sep));
  const stripped = nonFolder.map(f => stripBepInExPrefix(f, kind));

  let allHaveTopLevel = stripped.length > 0;
  const topLevelFolders = new Set();
  for (const f of stripped) {
    const parts = f.split(/[\\\/]/).filter(p => p.length > 0);
    if (parts.length < 2) {
      allHaveTopLevel = false;
      break;
    }
    topLevelFolders.add(parts[0].toLowerCase());
  }

  let instructions;
  if (allHaveTopLevel && topLevelFolders.size === 1) {
    instructions = nonFolder.map((src, i) => ({
      type: 'copy',
      source: src,
      destination: stripped[i],
    }));
  } else {
    const wrapName = pickWrapName(stripped, destinationPath);
    instructions = nonFolder.map((src, i) => ({
      type: 'copy',
      source: src,
      destination: path.join(wrapName, stripped[i]),
    }));
  }
  instructions.push({ type: 'setmodtype', value: modType });
  return { instructions };
}

function testBepInExPatcher(files, gameId) {
  if (gameId !== GAME_ID || isPackArchive(files)) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  const hasPatcherContent = files.some(f => /^BepInEx[\\\/]patchers[\\\/].+\.dll$/i.test(f));
  return Promise.resolve({ supported: hasPatcherContent, requiredFiles: [] });
}

function installBepInExPatcher(files, destinationPath) {
  return Promise.resolve(
    buildWrappedInstructions(files, destinationPath, 'patcher', BEPINEX_PATCHER_MODTYPE)
  );
}

function testBepInExPlugin(files, gameId) {
  if (gameId !== GAME_ID || isPackArchive(files)) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  const hasPatcherContent = files.some(f => /^BepInEx[\\\/]patchers[\\\/].+\.dll$/i.test(f));
  const hasPluginContent = files.some(f => /^BepInEx[\\\/]plugins[\\\/].+\.dll$/i.test(f));
  const hasRootDll = files.some(f => /^[^\\\/]+\.dll$/i.test(f));
  if (hasPatcherContent && !hasPluginContent && !hasRootDll) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  const hasAnyDll = files.some(f => /\.dll$/i.test(f));
  return Promise.resolve({ supported: hasAnyDll, requiredFiles: [] });
}

function installBepInExPlugin(files, destinationPath) {
  return Promise.resolve(
    buildWrappedInstructions(files, destinationPath, 'plugin', BEPINEX_PLUGIN_MODTYPE)
  );
}

function isBepInExInstalled(api) {
  const state = api.getState();
  const mods = state.persistent.mods[GAME_ID] || {};
  return Object.values(mods).some(m => m && m.type === BEPINEX_PACK_MODTYPE);
}

function promptInstallBepInEx(api) {
  if (selectors.activeGameId(api.getState()) !== GAME_ID) {
    return;
  }
  if (isBepInExInstalled(api)) {
    return;
  }
  api.sendNotification({
    id: `${GAME_ID}-install-prompt`,
    type: 'info',
    title: 'BepInEx required',
    message: 'Graveyard Keeper uses the BepInEx modding framework. Click Install BepInEx 32-bit on the Mods tab toolbar to set it up. Steam and GOG both run the 32-bit game.',
    noDismiss: false,
    actions: [
      {
        title: 'Dismiss',
        action: (dismiss) => dismiss(),
      },
    ],
  });
}

async function installBepInEx(api, bitness) {
  const variant = BEPINEX_VARIANTS[bitness];
  if (!variant) {
    log('error', `installBepInEx called with unknown bitness: ${bitness}`);
    return;
  }
  const NOTIF_ID = `${GAME_ID}-bepinex-installing`;

  if (isBepInExInstalled(api)) {
    api.sendNotification({
      id: `${GAME_ID}-bepinex-already`,
      type: 'info',
      message: 'BepInEx is already installed for Graveyard Keeper.',
      displayMS: 4000,
    });
    return;
  }

  api.sendNotification({
    id: NOTIF_ID,
    message: `Downloading BepInEx (${variant.label}) for Graveyard Keeper`,
    type: 'activity',
    noDismiss: true,
    allowSuppress: false,
  });

  if (api.ext && typeof api.ext.ensureLoggedIn === 'function') {
    await api.ext.ensureLoggedIn();
  }

  try {
    const dlInfo = {
      game: GAME_ID,
      name: variant.archive,
    };
    const dlId = await util.toPromise(cb =>
      api.events.emit('start-download', [variantNxmUrl(bitness)], dlInfo, undefined, cb, undefined, { allowInstall: false }));
    const modId = await util.toPromise(cb =>
      api.events.emit('start-install-download', dlId, { allowAutoEnable: false }, cb));

    const profileId = selectors.lastActiveProfileForGame(api.getState(), GAME_ID);
    if (profileId && modId) {
      util.batchDispatch(api.store, [
        actions.setModType(GAME_ID, modId, BEPINEX_PACK_MODTYPE),
        actions.setModAttribute(GAME_ID, modId, 'customFileName', `BepInEx Pack (${variant.label})`),
        actions.setModsEnabled(api, profileId, [modId], true, {
          allowAutoDeploy: true,
          installed: true,
        }),
      ]);
    }

    api.sendNotification({
      id: `${GAME_ID}-bepinex-done`,
      type: 'success',
      message: `BepInEx (${variant.label}) installed. Deploy mods to finish setup.`,
      displayMS: 6000,
    });
  } catch (err) {
    api.showErrorNotification(`Failed to download/install BepInEx (${variant.label})`, err, { allowReport: false });
    util.opn(BEPINEX_PAGE_URL).catch(() => null);
  } finally {
    api.dismissNotification(NOTIF_ID);
  }
}

function pluginsPathFor(api) {
  const gamePath = util.getSafe(api.getState(), ['settings', 'gameMode', 'discovered', GAME_ID, 'path'], undefined);
  return gamePath ? path.join(gamePath, 'BepInEx', 'plugins') : undefined;
}

function patchersPathFor(api) {
  const gamePath = util.getSafe(api.getState(), ['settings', 'gameMode', 'discovered', GAME_ID, 'path'], undefined);
  return gamePath ? path.join(gamePath, 'BepInEx', 'patchers') : undefined;
}

function gameRootFor(api) {
  return util.getSafe(api.getState(), ['settings', 'gameMode', 'discovered', GAME_ID, 'path'], undefined);
}

function resourcesPathFor(api) {
  const gamePath = gameRootFor(api);
  return gamePath ? path.join(gamePath, 'Graveyard Keeper_Data') : undefined;
}

function saveGamePath() {
  const home = os.homedir();
  switch (process.platform) {
    case 'win32':
      return path.join(home, 'AppData', 'LocalLow', 'Lazy Bear Games', 'Graveyard Keeper');
    case 'darwin':
      return path.join(home, 'Library', 'Application Support', 'Lazy Bear Games', 'Graveyard Keeper');
    case 'linux':
      return path.join(home, '.config', 'unity3d', 'Lazy Bear Games', 'Graveyard Keeper');
    default:
      return undefined;
  }
}

function testSaveGame(files, gameId) {
  if (gameId !== GAME_ID) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  if (files.some(f => /\.dll$/i.test(f))) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  const hasDat = files.some(f => /\.dat$/i.test(path.basename(f)));
  const hasInfo = files.some(f => /\.info$/i.test(path.basename(f)));
  return Promise.resolve({ supported: hasDat && hasInfo, requiredFiles: [] });
}

function installSaveGame(files) {
  const instructions = files
    .filter(f => !f.endsWith(path.sep))
    .map(f => ({ type: 'copy', source: f, destination: path.basename(f) }));
  instructions.push({ type: 'setmodtype', value: GYK_SAVE_MODTYPE });
  return Promise.resolve({ instructions });
}

function testResources(files, gameId) {
  if (gameId !== GAME_ID) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  if (files.some(f => /\.dll$/i.test(f))) {
    return Promise.resolve({ supported: false, requiredFiles: [] });
  }
  const hasAssets = files.some(f => /^resources\.assets/i.test(path.basename(f)));
  return Promise.resolve({ supported: hasAssets, requiredFiles: [] });
}

function installResources(files) {
  const instructions = files
    .filter(f => !f.endsWith(path.sep))
    .map(f => ({ type: 'copy', source: f, destination: path.basename(f) }));
  instructions.push({ type: 'setmodtype', value: GYK_RESOURCES_MODTYPE });
  return Promise.resolve({ instructions });
}

function main(context) {
  context.requireExtension('modtype-bepinex');
  log('info', `Registering game with ID: ${GAME_ID}`);

  const extraModTypesEnabled = isExtraModTypesEnabled();
  let userIntentExtraEnabled = extraModTypesEnabled;
  log('info', `GYK extra mod types (saves/resources) enabled: ${extraModTypesEnabled}`);

  context.registerGame({
    id: GAME_ID,
    name: 'Graveyard Keeper',
    logo: 'gameart.jpg',
    mergeMods: true,
    queryPath: () => findGame(context.api),
    queryModPath: () => path.join('BepInEx', 'plugins'),
    requiresLauncher,
    executable: () => 'Graveyard Keeper.exe',
    setup,
    requiredFiles: [
      'Graveyard Keeper.exe'
    ],
    environment: {
      SteamAPPId: STEAM_ID,
      gogAPPId: GOG_ID
    },
    details: {
      steamAppId: STEAM_ID,
      gogAppId: GOG_ID
    },
  });

  context.registerModType(
    BEPINEX_PACK_MODTYPE,
    25,
    (gameId) => gameId === GAME_ID,
    () => gameRootFor(context.api),
    () => Promise.resolve(false),
    { name: 'BepInEx Pack' }
  );

  context.registerModType(
    BEPINEX_PATCHER_MODTYPE,
    27,
    (gameId) => gameId === GAME_ID,
    () => patchersPathFor(context.api),
    () => Promise.resolve(false),
    { name: 'BepInEx Patcher' }
  );

  context.registerModType(
    BEPINEX_PLUGIN_MODTYPE,
    30,
    (gameId) => gameId === GAME_ID,
    () => pluginsPathFor(context.api),
    () => Promise.resolve(false),
    { name: 'BepInEx Plugin' }
  );

  if (extraModTypesEnabled) {
    context.registerModType(
      GYK_SAVE_MODTYPE,
      28,
      (gameId) => gameId === GAME_ID,
      () => saveGamePath(),
      () => Promise.resolve(false),
      { name: 'Save Game' }
    );

    context.registerModType(
      GYK_RESOURCES_MODTYPE,
      29,
      (gameId) => gameId === GAME_ID,
      () => resourcesPathFor(context.api),
      () => Promise.resolve(false),
      { name: 'Resource Replacement' }
    );
  }

  context.registerInstaller('bepinex-pack-gyk-installer', 25, testBepInExPack, installBepInExPack);
  context.registerInstaller('bepinex-patcher-gyk-installer', 27, testBepInExPatcher, installBepInExPatcher);
  if (extraModTypesEnabled) {
    context.registerInstaller('gyk-save-installer', 28, testSaveGame, installSaveGame);
    context.registerInstaller('gyk-resources-installer', 29, testResources, installResources);
  }
  context.registerInstaller('bepinex-plugin-gyk-installer', 30, testBepInExPlugin, installBepInExPlugin);

  context.registerAction('mod-icons', 300, 'download', {}, 'Install BepInEx 64-bit', () => {
    installBepInEx(context.api, 64).catch(err => {
      log('error', `Unhandled error installing BepInEx (64-bit): ${err.message}`);
    });
  }, () => {
    try {
      const state = context.api.getState();
      if (selectors.activeGameId(state) !== GAME_ID) {
        return false;
      }
      return discoveredStoreFor(context.api) === 'steam';
    } catch (err) {
      return false;
    }
  });

  context.registerAction('mod-icons', 301, 'download', {}, 'Install BepInEx 32-bit', () => {
    installBepInEx(context.api, 32).catch(err => {
      log('error', `Unhandled error installing BepInEx (32-bit): ${err.message}`);
    });
  }, () => {
    try {
      const state = context.api.getState();
      if (selectors.activeGameId(state) !== GAME_ID) {
        return false;
      }
      return discoveredStoreFor(context.api) === 'gog';
    } catch (err) {
      return false;
    }
  });

  context.registerAction('mod-icons', 305, 'open-ext', {}, 'Open Save Games Folder', () => {
    const savePath = saveGamePath();
    if (!savePath) {
      log('warn', 'No save games path is defined for this platform.');
      return;
    }
    fs.ensureDirWritableAsync(savePath)
      .then(() => util.opn(savePath))
      .catch(err => log('warn', `Could not open save games folder at ${savePath}: ${err.message}`));
  }, () => {
    const state = context.api.getState();
    return selectors.activeGameId(state) === GAME_ID;
  });

  context.registerAction('mod-icons', 310, 'settings', {}, 'Enable Save & Resources Mod Types', () => {
    try {
      writeExtensionSettings({ extraModTypesEnabled: true });
      userIntentExtraEnabled = true;
      postRestartNotification(context.api,
        'Save & Resources mod types will be active after restarting Vortex.\n\n'
        + 'Important: this typically forces Vortex to use symlink deployment. '
        + 'Save game files live under %APPDATA%\\LocalLow\\Lazy Bear Games\\Graveyard Keeper, '
        + 'so if your game is not on the same drive as your home/AppData folder, hardlink deployment '
        + 'will be unavailable while these mod types are enabled. Disable them again from the Mods tab '
        + 'toolbar if you need to switch back.',
        'warning');
    } catch (err) {
      context.api.showErrorNotification('Failed to update extension settings', err, { allowReport: false });
    }
  }, () => {
    const state = context.api.getState();
    return selectors.activeGameId(state) === GAME_ID && !userIntentExtraEnabled;
  });

  context.registerAction('mod-icons', 311, 'settings', {}, 'Disable Save & Resources Mod Types', () => {
    try {
      writeExtensionSettings({ extraModTypesEnabled: false });
      userIntentExtraEnabled = false;
      postRestartNotification(context.api,
        'Save & Resources mod types will be removed after restarting Vortex. Any save or resource mods currently managed through Vortex will become unmanageable until you re-enable them.');
    } catch (err) {
      context.api.showErrorNotification('Failed to update extension settings', err, { allowReport: false });
    }
  }, () => {
    const state = context.api.getState();
    return selectors.activeGameId(state) === GAME_ID && userIntentExtraEnabled;
  });

  context.once(() => {
    context.api.events.on('gamemode-activated', (gameId) => {
      if (gameId === GAME_ID) {
        promptInstallBepInEx(context.api);
      }
    });

    const clearStorePersistence = () => {
      if (getSelectedStore() !== undefined) {
        log('info', 'Clearing persisted GK store choice; next discovery will prompt the user again.');
        setSelectedStore(undefined);
      }
    };

    context.api.onStateChange(['settings', 'gameMode', 'discovered', GAME_ID], (prev, current) => {
      const hadPath = !!(prev && prev.path);
      const hasPath = !!(current && current.path);
      if (hadPath && !hasPath) {
        clearStorePersistence();
      }
    });

    context.api.onStateChange(['persistent', 'profiles'], (prev, current) => {
      const hadGykProfile = Object.values(prev || {}).some(p => p && p.gameId === GAME_ID);
      const hasGykProfile = Object.values(current || {}).some(p => p && p.gameId === GAME_ID);
      if (hadGykProfile && !hasGykProfile) {
        log('info', 'Last GK profile removed (Unmanage); clearing persistence and discovery so re-Manage prompts the dialog.');
        clearStorePersistence();
        context.api.store.dispatch(actions.clearDiscoveredGame(GAME_ID));
      }
    });
  });
}

module.exports = {
  default: main
};
