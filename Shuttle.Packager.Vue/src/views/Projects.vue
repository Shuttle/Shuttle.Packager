<template>
  <v-card flat class="overflow-visible">
    <v-card-title class="s-card-title">
      <s-title :title="$t('projects')" />
    </v-card-title>
    <div class="flex flex-wrap items-center gap-3 px-4 pb-3">
      <v-chip-group :model-value="preset" @update:model-value="applyPreset" mandatory selected-class="text-primary"
        class="py-0">
        <v-chip v-for="item in presets" :key="item.value" :value="item.value" :prepend-icon="item.icon" filter
          size="small" variant="outlined">
          {{ item.title }}
        </v-chip>
      </v-chip-group>
      <v-menu v-for="filter in visibleFilters" :key="filter.key" v-model="openFilterMenus[filter.key]"
        :close-on-content-click="false" location="bottom start">
        <template v-slot:activator="{ props: menuProps }">
          <v-chip v-bind="menuProps" :prepend-icon="filter.icon" color="primary" variant="tonal" size="small" closable
            @click:close="clearFilter(filter.key)">
            {{ describeFilter(filter.key) }}
          </v-chip>
        </template>
        <v-card min-width="320" class="p-3" :data-filter-editor="filter.key">
          <v-text-field v-if="filter.key === 'packageReference'" v-model="packageReferenceFilter"
            :label="t('package-reference')" :prepend-inner-icon="mdiMagnify" density="compact" variant="solo-filled"
            flat hide-details clearable @keydown.enter="openFilterMenus[filter.key] = false" />
        </v-card>
      </v-menu>
      <v-menu v-if="availableFilters.length > 0" location="bottom start">
        <template v-slot:activator="{ props: menuProps }">
          <v-btn v-bind="menuProps" :prepend-icon="mdiFilterPlusOutline" size="small" variant="outlined" rounded
            color="primary">
            {{ t("add-filter") }}
          </v-btn>
        </template>
        <v-list density="compact">
          <v-list-item v-for="filter in availableFilters" :key="filter.key" :prepend-icon="filter.icon"
            :title="filter.title" @click="addFilter(filter.key)" />
        </v-list>
      </v-menu>
      <v-btn v-if="hasNonDefaultFilters" :prepend-icon="mdiFilterRemoveOutline" size="small" variant="outlined" rounded
        color="secondary" @click="clearFilters">
        {{ t("clear-filters") }}
      </v-btn>
      <v-spacer />
      <v-menu :close-on-content-click="false" location="bottom end">
        <template v-slot:activator="{ props: menuProps }">
          <v-btn v-bind="menuProps" :icon="mdiCogOutline" size="small" variant="text"
            v-tooltip="t('options')"></v-btn>
        </template>
        <v-card min-width="320" class="p-3 flex flex-col gap-3">
          <v-switch v-model="allowPush" :label="t('allow-push')" color="primary" density="compact" hide-details />
          <v-select v-model="packageOptions.packageSourceName" :items="packageSources" item-title="name"
            item-value="name" :label="t('package-source')" density="compact" variant="solo-filled" flat clearable
            hide-details />
          <v-btn-toggle v-model="packageOptions.configuration" variant="outlined" density="compact" group mandatory
            class="w-full">
            <v-btn value="Debug" class="flex-1">
              {{ t("debug") }}
            </v-btn>
            <v-btn value="Release" class="flex-1">
              {{ t("release") }}
            </v-btn>
          </v-btn-toggle>
        </v-card>
      </v-menu>
      <v-btn :icon="mdiRefresh" size="small" variant="text" :loading="busy" @click="reload"
        v-tooltip="t('reload')"></v-btn>
    </div>
    <div class="flex flex-wrap items-center gap-3 px-4 pb-3">
      <div class="w-full sm:w-80">
        <v-text-field v-model="search" :label="t('find-in-results')" :prepend-inner-icon="mdiTextSearch"
          density="compact" variant="solo-filled" flat hide-details clearable />
      </div>
      <span class="text-medium-emphasis text-sm">{{ resultCount }}</span>
    </div>
    <v-divider></v-divider>
    <div class="flex flex-col lg:flex-row items-stretch">
      <v-data-table class="flex-1 min-w-0 self-stretch lg:self-start" :items="displayedItems" :headers="headers" :mobile="null" density="default"
        mobile-breakpoint="md" :loading="busy" v-model="selected" show-select item-selectable="selectable" item-value="id">
        <template v-slot:header.action="">
          <div class="s-strip my-2">
            <v-btn :icon="mdiPlay" size="x-small" @click="build()"></v-btn>
            <v-btn :icon="mdiPlayBoxOutline" size="x-small" @click="pack()"></v-btn>
            <v-btn v-if="allowPush" :icon="mdiUploadBoxOutline" size="x-small" @click="push()"></v-btn>
            <v-btn :icon="mdiHexadecimal" size="x-small" @click="getLatestVersion()"></v-btn>
          </div>
        </template>
        <template v-slot:item.action="{ item }">
          <div class="flex flex-row items-center gap-2">
            <!-- the menu opens beyond the log button, when there is one, so that the button remains reachable -->
            <v-speed-dial location="right center" transition="fade-transition" class="s-strip" open-on-hover
              :offset="item.log ? 48 : 8" :close-delay="item.log ? 300 : 100">
              <template v-slot:activator="{ props: activatorProps }">
                <v-btn v-bind="activatorProps" :icon="mdiDotsHorizontalCircleOutline"></v-btn>
              </template>

              <div class="p-4 bg-neutral-700 border border-primary rounded-full gap-2 flex" :key="item.id">
                <v-btn v-if="item.selectable" :icon="mdiPlay" size="x-small" @click="build(item)"
                  :disabled="item.busy"></v-btn>
                <v-btn v-if="item.selectable" :icon="mdiPlayBoxOutline" size="x-small" @click="pack(item)"
                  :disabled="item.busy"></v-btn>
                <v-btn v-if="item.selectable && allowPush" :icon="mdiUploadBoxOutline" size="x-small" @click="push(item)"
                  :disabled="item.busy"></v-btn>
                <v-btn v-if="item.selectable" :icon="mdiHexadecimal" size="x-small" @click="getLatestVersion(item)"
                  :disabled="item.busy"></v-btn>
                <v-btn :icon="mdiApplicationOutline" size="x-small" @click="open(item)"></v-btn>
                <v-btn v-if="item.kind === 'project'" :icon="mdiOpenInNew" size="x-small"
                  :href="`https://www.nuget.org/packages/${item.name}`" target="_blank"></v-btn>
                <v-btn v-if="item.kind === 'project'" :icon="mdiLink" size="x-small"
                  @click="packageReferenceFilter = item.name"
                  v-tooltip="t('filter-by-value', { value: item.name })"></v-btn>
              </div>
            </v-speed-dial>
            <v-btn :icon="item.status === 'failed' ? mdiTextBoxRemoveOutline : mdiTextBoxOutline" size="x-small"
              :variant="item.id === logProjectId ? 'tonal' : 'text'" :aria-label="t('show-log')"
              :class="[item.log ? '' : 'invisible', item.status === 'failed' ? 'text-orange-400' : '']"
              @click="toggleLog(item)" v-tooltip="t('show-log')"></v-btn>
          </div>
        </template>
        <template v-slot:item.name="{ item }">
          <div class="flex flex-col my-2">
            <div class="flex flex-row items-center gap-2">
              <div>{{ item.name }}</div>
              <v-chip v-if="item.kind === 'group'" :prepend-icon="mdiLockOutline" size="x-small" color="primary"
                variant="tonal" @click.stop="toggleIndividual(item.id)"
                v-tooltip="`${t('lock-step-hint')}. ${t('lock-step-switch-hint')}`">{{ t("lock-step") }}</v-chip>
              <v-chip v-if="item.kind === 'project' && !!item.packageGroupId" :prepend-icon="mdiLockOpenVariantOutline"
                size="x-small" color="warning" variant="tonal" @click.stop="toggleIndividual(item.packageGroupId)"
                v-tooltip="t('lock-step-individual-hint', { name: item.packageGroupName })">{{ t("lock-step-individual")
                }}</v-chip>
              <v-icon :icon="getIcon(item)" @click.stop="togglePackageReferences(item)" class="text-neutral-500"
                v-tooltip="item.kind === 'group' ? t('packages') : t('package-references')" />
            </div>
            <div class="text-neutral-600 hover:text-neutral-300 wrap-anywhere">{{ item.folder }}</div>
            <div v-if="item.showPackageReferences && item.kind === 'group'" class="flex flex-col gap-2 mt-2">
              <v-chip v-for="member in item.members" :key="member.id" density="compact" class="text-xs text-neutral-500"
                :prepend-icon="mdiPackageVariantClosed" @click.stop
                v-tooltip="t('release-tier', { tier: member.tier })">{{ `${member.tier} · ${member.name}@${member.version}`
                }}</v-chip>
            </div>
            <div v-if="item.showPackageReferences && item.kind === 'project'" class="flex flex-col gap-2 mt-2">
              <v-chip v-for="packageReference in item.packageReferences" :key="packageReference.name" density="compact"
                class="text-xs text-neutral-500" @click.stop="packageReferenceFilter = packageReference.name"
                v-tooltip="t('filter-by-value', { value: packageReference.name })">{{
                  `${packageReference.name}@${packageReference.version}` }}</v-chip>
            </div>
          </div>
          <v-progress-linear v-if="item.busy" indeterminate />
        </template>
        <template v-slot:item.version="{ item }">
          <div class="grid grid-cols-[1fr_auto] items-center gap-x-2 my-2">
            <span v-if="item.kind === 'group' && !item.version" class="text-orange-400"
              v-tooltip="t('mixed-versions')">{{ (item.versions ?? []).join(" | ") }}</span>
            <span v-else-if="isSharedVersion(item)" class="text-medium-emphasis"
              v-tooltip="t('shared-version-file', { path: item.versionFilePath })">{{ item.version }}</span>
            <span v-else>{{ item.version }}</span>
            <div class="flex flex-row items-center">
              <v-btn :icon="mdiPencilOutline" size="x-small" variant="text" :aria-label="t('edit-version')"
                :class="isVersioned(item) && !isSharedVersion(item) ? '' : 'invisible'" @click="openVersion(item)"
                v-tooltip="t('edit-version')"></v-btn>
              <v-btn :icon="mdiContentCopy" size="x-small" variant="text" :aria-label="t('copy-version')"
                :class="item.version ? '' : 'invisible'" @click="copyVersion(item)"
                v-tooltip="t('copy-version')"></v-btn>
            </div>
            <div v-if="!!item.latestVersion" class="flex flex-row items-center justify-end gap-1 text-sm"
              :class="item.latestVersion !== item.version ? 'text-orange-400' : 'text-neutral-500'"
              v-tooltip="t('latest-version')">
              <v-icon v-if="item.latestVersion !== item.version" :icon="mdiNotEqualVariant" size="small" />
              <span>{{ item.latestVersion }}</span>
            </div>
          </div>
        </template>
        <template v-slot:no-data>
          <div class="flex flex-col items-center gap-3 py-4">
            <span class="text-medium-emphasis">{{ t("no-results") }}</span>
            <v-btn v-if="hasNonDefaultFilters" :prepend-icon="mdiFilterRemoveOutline" size="small" variant="outlined"
              rounded color="secondary" @click="clearFilters">
              {{ t("clear-filters") }}
            </v-btn>
          </div>
        </template>
      </v-data-table>
      <!-- on large screens the panel is taken out of the flow so that the table alone determines the height -->
      <div v-if="logProject"
        class="w-full lg:w-2/5 shrink-0 relative h-[calc(100vh-5rem)] lg:h-auto lg:min-h-80 border-0 lg:border-l border-solid border-neutral-700">
        <div class="h-full lg:absolute lg:inset-0">
          <div
            class="h-full lg:h-[min(100%,calc(100vh-1rem))] lg:sticky lg:top-2 flex flex-col pt-4 pb-2">
            <div class="flex flex-row items-center gap-2 px-4">
              <v-icon v-if="logProject.status === 'failed'" :icon="mdiAlert" class="text-orange-400" />
              <div class="font-semibold flex-1 min-w-0 truncate">{{ logProject.name }}</div>
              <v-btn :icon="mdiClose" size="x-small" variant="text" :aria-label="t('close')" @click="closeLog"
                v-tooltip="t('close')"></v-btn>
            </div>
            <v-progress-linear v-if="logProject.busy" indeterminate />
            <div class="s-expand-container mb-0 border-x-0 rounded-none flex-1 min-h-0 overflow-auto font-mono wrap-anywhere bg-neutral-900 text-neutral-300">
              <pre class="whitespace-pre-wrap">{{ logProject.log }}</pre>
            </div>
          </div>
        </div>
      </div>
    </div>
    <v-dialog v-model="versionDialogOpen" max-width="420">
      <v-card :title="t('edit-version')" :subtitle="versionProject?.name">
        <form @submit.prevent="setVersion">
          <v-card-text>
            <v-text-field v-model="nextVersion" :label="t('version')" density="compact" variant="solo-filled" flat
              hide-details autofocus :disabled="savingVersion" />
          </v-card-text>
          <v-card-actions>
            <v-spacer />
            <v-btn :text="t('cancel')" color="secondary" variant="text" :disabled="savingVersion"
              @click="versionDialogOpen = false"></v-btn>
            <v-btn :text="t('save')" type="submit" color="primary" variant="flat" :loading="savingVersion"
              :disabled="!canSaveVersion"></v-btn>
          </v-card-actions>
        </form>
      </v-card>
    </v-dialog>
  </v-card>
</template>

<script lang="ts" setup>
import { api } from '@/api';
import {
  mdiAlert,
  mdiApplicationOutline,
  mdiClose,
  mdiCogOutline,
  mdiContentCopy,
  mdiDotsHorizontalCircleOutline,
  mdiFilterPlusOutline,
  mdiFilterRemoveOutline,
  mdiHexadecimal,
  mdiInfinity,
  mdiLink,
  mdiLinkOff,
  mdiLockOpenVariantOutline,
  mdiLockOutline,
  mdiMagnify,
  mdiNotEqualVariant,
  mdiNumeric,
  mdiNumericOff,
  mdiOpenInNew,
  mdiPackageVariantClosed,
  mdiPencilOutline,
  mdiPlay,
  mdiPlayBoxOutline,
  mdiRefresh,
  mdiTextBoxOutline,
  mdiTextBoxRemoveOutline,
  mdiTextSearch,
  mdiUploadBoxOutline
} from '@mdi/js';
import type { PackageGroup, PackageOptions, PackageResult, PackageSource, PackageVersion, Project } from '@/packager';
import { computed, nextTick, onMounted, ref, type Ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { useSnackbarStore } from '@/stores/snackbar';

const { t } = useI18n({ useScope: 'global' });
const snackbarStore = useSnackbarStore();

type ProjectType = "versioned" | "unversioned" | "all";
type FilterKey = "packageReference";

const defaultProjectType: ProjectType = "versioned";

const busy: Ref<boolean> = ref(false);
const search: Ref<string | null> = ref('')
const packageReferenceFilter: Ref<string | null> = ref('')
const logProjectId: Ref<string | null> = ref(null)
const allowPush: Ref<boolean> = ref(false)
const projectType: Ref<ProjectType> = ref(defaultProjectType)
const packageSources: Ref<PackageSource[]> = ref([]);
const projects: Ref<Project[]> = ref([]);
const selected: Ref<string[]> = ref([]);
const packageOptions: Ref<PackageOptions> = ref({
  configuration: "Debug"
})

// lock-step package groups that are temporarily shown (and released) as individually versioned packages
const individualStorageKey = "packager:individual-package-groups";

const readIndividualGroupIds = (): string[] => {
  try {
    const value = JSON.parse(localStorage.getItem(individualStorageKey) ?? "[]");

    return Array.isArray(value) ? value.filter(item => typeof item === "string") : [];
  } catch {
    return [];
  }
}

const individualGroupIds: Ref<string[]> = ref(readIndividualGroupIds());

const isIndividual = (packageGroupId?: string) =>
  !!packageGroupId && individualGroupIds.value.includes(packageGroupId);

const toggleIndividual = (packageGroupId?: string) => {
  if (!packageGroupId) {
    return;
  }

  individualGroupIds.value = isIndividual(packageGroupId)
    ? individualGroupIds.value.filter(id => id !== packageGroupId)
    : [...individualGroupIds.value, packageGroupId];

  localStorage.setItem(individualStorageKey, JSON.stringify(individualGroupIds.value));

  // rows that are no longer shown must not stay selected
  const visibleIds = new Set(visibleProjects.value.map(project => project.id));

  selected.value = selected.value.filter(id => visibleIds.has(id));
}

// a lock-step group is shown either as its single group row or, when switched to individual, as its member packages
const visibleProjects = computed(() =>
  projects.value.filter(project =>
    project.kind === "group"
      ? !isIndividual(project.id)
      : !project.packageGroupId || isIndividual(project.packageGroupId)));

const headers: any[] = [
  {
    value: "action",
    headerProps: {
      class: "w-1"
    }
  },
  {
    headerProps: {
      class: "w-1"
    },
    cellProps: {
      class: "whitespace-nowrap text-right"
    },
    title: t("version"),
    value: "version",
  },
  {
    title: t("name"),
    value: "name",
  },
];

const presets = computed(() => [
  { value: "versioned", title: t("versioned"), icon: mdiNumeric },
  { value: "unversioned", title: t("unversioned"), icon: mdiNumericOff },
  { value: "all", title: t("all"), icon: mdiInfinity },
]);

const preset = computed(() => projectType.value);

const applyPreset = (value: unknown) => {
  if (value === "versioned" || value === "unversioned" || value === "all") {
    projectType.value = value;
  }
}

const filterDefinitions = computed(() => [
  { key: "packageReference" as FilterKey, title: t("package-reference"), icon: mdiLink },
]);

const addedFilters: Ref<FilterKey[]> = ref([]);
const openFilterMenus: Ref<Partial<Record<FilterKey, boolean>>> = ref({});

const hasValue = (key: FilterKey) => {
  switch (key) {
    case "packageReference":
      return !!packageReferenceFilter.value;
  }
}

const visibleFilters = computed(() =>
  filterDefinitions.value.filter(filter => hasValue(filter.key) || addedFilters.value.includes(filter.key)));

const availableFilters = computed(() =>
  filterDefinitions.value.filter(filter => !visibleFilters.value.some(visible => visible.key === filter.key)));

const describeFilter = (key: FilterKey) => {
  const definition = filterDefinitions.value.find(filter => filter.key === key);

  switch (key) {
    case "packageReference":
      return packageReferenceFilter.value ? `${definition?.title}: ${packageReferenceFilter.value}` : definition?.title;
  }
}

const addFilter = async (key: FilterKey) => {
  if (!addedFilters.value.includes(key)) {
    addedFilters.value.push(key);
  }

  await nextTick();

  openFilterMenus.value[key] = true;

  // the editor is only focusable once the menu content has rendered and the "Add filter" menu has closed
  setTimeout(() => document.querySelector<HTMLInputElement>(`[data-filter-editor="${key}"] input`)?.focus(), 250);
}

const clearFilter = (key: FilterKey) => {
  switch (key) {
    case "packageReference":
      packageReferenceFilter.value = '';
      break;
  }

  addedFilters.value = addedFilters.value.filter(item => item !== key);
  openFilterMenus.value[key] = false;
}

const hasNonDefaultFilters = computed(() =>
  projectType.value !== defaultProjectType || filterDefinitions.value.some(filter => hasValue(filter.key)));

const clearFilters = () => {
  projectType.value = defaultProjectType;
  filterDefinitions.value.forEach(filter => clearFilter(filter.key));
}

const filteredProjects = computed(() => {
  const packageReferenceMatch = (packageReferenceFilter.value ?? '').toLowerCase();

  let result = visibleProjects.value.filter(project =>
    (projectType.value === "versioned" && isVersioned(project)) ||
    (projectType.value === "unversioned" && !isVersioned(project)) ||
    (projectType.value === "all")
  );

  if (packageReferenceMatch) {
    result = result.filter(project => getPackageReferences(project).some(reference => reference.name.toLowerCase().includes(packageReferenceMatch)))

    result.forEach(project => project.showPackageReferences = true);
  }

  return result;
})

const isVersioned = (project: Project) =>
  !!project.version || (project.versions ?? []).length > 0;

// the version is declared in a file shared by the lock-step group, so it cannot be set for an individual package
const isSharedVersion = (project: Project) =>
  project.kind === "project" && !!project.packageGroupId && !!project.sharesVersionFile;

const getPackageReferences = (project: Project) =>
  project.kind === "group"
    ? (project.members ?? []).flatMap(member => member.packageReferences ?? [])
    : project.packageReferences ?? [];

// lock-step package groups are served by their own endpoints
const getResourcePath = (project: Project) =>
  `${project.kind === "group" ? "package-groups" : "projects"}/${project.id}`;

const matchesSearch = (project: Project, match: string) =>
  [project.version, project.name, project.folder, project.latestVersion]
    .some(value => (value ?? '').toLowerCase().includes(match));

const displayedItems = computed(() => {
  const match = (search.value ?? '').trim().toLowerCase();

  return match
    ? filteredProjects.value.filter(project => matchesSearch(project, match))
    : filteredProjects.value;
})

const resultCount = computed(() => {
  const total = filteredProjects.value.length;
  const count = displayedItems.value.length;

  return count === total
    ? t("result-count", { count: total }, total)
    : t("result-count-of", { count, total });
})

const getIcon = (project: Project) => {
  return project.showPackageReferences ? mdiLinkOff : mdiLink;
}

const togglePackageReferences = (project: Project) => {
  project.showPackageReferences = !project.showPackageReferences;
}

// the log stays visible while a command is running for the project, even though the previous output has been cleared
const logProject = computed(() =>
  visibleProjects.value.find(project => project.id === logProjectId.value && (project.busy || !!project.log)));

const closeLog = () => {
  logProjectId.value = null;
}

const toggleLog = (project: Project) => {
  logProjectId.value = logProjectId.value === project.id ? null : project.id;
}

const push = async (project?: Project) => {
  await execute("push", project)
}

const build = async (project?: Project) => {
  await execute("build", project)
}

const pack = async (project?: Project) => {
  await execute("pack", project)
}

const getProject = (id: string) => {
  const result = projects.value.find(item => item.id === id)

  if (!result) {
    throw new Error(`Could not find project with id '${id}'.`)
  }

  return result;
}

const getLatestVersion = (project?: Project) => {
  const items = project ? [project] : selected.value.map(id => getProject(id));

  items.forEach(async item => {
    item.busy = true

    try {
      item.log = ''

      if (logProjectId.value === item.id) {
        closeLog();
      }

      const result = await api.get<PackageVersion>(`${getResourcePath(item)}/package-version`, {
        params: { packageSourceName: packageOptions.value.packageSourceName }
      })

      item.latestVersion = result.data.version
    } finally {
      item.busy = false;
    }
  });
}

const execute = async (command: string, project?: Project) => {
  const items = project ? [project] : selected.value.map(id => getProject(id));

  items.forEach(async item => {
    item.busy = true

    try {
      item.log = ''
      item.status = ''

      const result = await api.patch<PackageResult>(`${getResourcePath(item)}/${command}`, packageOptions.value)

      item.log = result.data.log;

      if (result.data.failed) {
        item.status = "failed"
      } else {
        item.status = "ok"
      }

    } finally {
      item.busy = false;
    }
  });
}

const open = async (project: Project) => {
  await api.patch(`${getResourcePath(project)}/open`)
}

const versionDialogOpen: Ref<boolean> = ref(false);
const versionProject: Ref<Project | undefined> = ref();
const nextVersion: Ref<string> = ref('');
const savingVersion: Ref<boolean> = ref(false);

const canSaveVersion = computed(() => {
  const version = nextVersion.value.trim();

  return !!version && version !== versionProject.value?.version;
});

const openVersion = (project: Project) => {
  versionProject.value = project;
  nextVersion.value = project.version || (project.versions ?? []).slice(-1)[0] || '';
  versionDialogOpen.value = true;
}

const copyVersion = async (project: Project) => {
  try {
    await navigator.clipboard.writeText(project.version);

    snackbarStore.open(t("version-copied", { version: project.version }));
  } catch {
    snackbarStore.open(t("version-copy-failed"));
  }
}

const setVersion = async () => {
  const project = versionProject.value;
  const version = nextVersion.value.trim();

  if (!project || !canSaveVersion.value || savingVersion.value) {
    return;
  }

  savingVersion.value = true;

  try {
    await api.patch(`${getResourcePath(project)}/property`, {
      name: "version",
      value: version
    })

    applyVersion(project, version);

    versionDialogOpen.value = false;
  } finally {
    savingVersion.value = false;
  }
}

const applyVersion = (project: Project, version: string) => {
  project.version = version;

  if (project.kind === "group") {
    project.versions = [version];
    (project.members ?? []).forEach(member => member.version = version);

    projects.value
      .filter(item => item.kind === "project" && item.packageGroupId === project.id)
      .forEach(item => item.version = version);
  } else if (project.packageGroupId) {
    // an individual release of a lock-step member leaves the group with mixed versions until the next group version is set
    const group = projects.value.find(item => item.kind === "group" && item.id === project.packageGroupId);

    if (group) {
      (group.members ?? []).filter(member => member.id === project.id).forEach(member => member.version = version);

      const versions = [...new Set((group.members ?? []).map(member => member.version))].sort();

      group.versions = versions;
      group.version = versions.length === 1 ? versions[0]! : '';
    }
  }
}

const fetchPackageSources = async () => {
  const response = await api.get("/package-sources");

  packageSources.value = response.data
}

const refresh = async () => {
  busy.value = true;

  try {
    const [projectResponse, packageGroupResponse] = await Promise.all([
      api.get<Project[]>("/projects"),
      api.get<PackageGroup[]>("/package-groups")
    ]);

    const groupNames = new Map(packageGroupResponse.data.map(group => [group.id, group.name]));

    // projects that belong to a lock-step package group are represented by the group's row unless the group is switched to individual
    const individual = projectResponse.data
      .map(item => ({
        ...item,
        kind: "project" as const,
        selectable: !!item.version,
        packageGroupName: item.packageGroupId ? groupNames.get(item.packageGroupId) : undefined
      }));

    const groups = packageGroupResponse.data.map((group): Project => ({
      id: group.id,
      name: group.name,
      filePath: group.folder,
      folder: group.folder,
      version: group.version,
      versions: group.versions,
      members: group.projects,
      packageReferences: [],
      kind: "group",
      selectable: true,
      busy: false,
      log: '',
      status: ''
    }));

    closeLog();

    projects.value = [...groups, ...individual];
  }
  finally {
    busy.value = false;
  }
}

const reload = async () => {
  busy.value = true;

  try {
    await api.patch("/projects/load");
  }
  finally {
    busy.value = false;
  }

  await refresh()
  await fetchPackageSources()
}

onMounted(async () => {
  await reload();
})
</script>
