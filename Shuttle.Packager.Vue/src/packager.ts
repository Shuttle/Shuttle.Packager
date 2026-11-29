export type Alert = {
  message: string;
  name: string;
  type?: "error" | "success" | "warning" | "info" | undefined;
  expire?: boolean;
  expirySeconds?: number;
  expiryDate?: Date;
  dismissable?: boolean;
  key?: string;
  variant?: string;
  visiblePercentage?: number;
};

export type AlertStoreState = {
  alerts: Alert[];
};

export type Configuration = {
  isOk: () => boolean;
  getErrorMessage: () => string;
  getUrl: () => string;
  isDebugging: () => boolean;
  getApiUrl: (path: string) => string;
};

export type ConfirmationOptions = {
  item?: any;
  onConfirm: (item?: any) => void;
  message?: string;
  title?: string;
};

export type ConfirmationStoreState = {
  isOpen: boolean;
  options?: ConfirmationOptions;
};

export type Env = {
  VITE_API_URL: string;
};

export type FormTitle = {
  title: string;
  closePath?: string;
  closeClick?: () => void;
  type?: "borderless" | "normal";
};

export type PackageVersion = {
  version: string;
};

export type PackageOptions = {
  configuration: string;
  packageSourceName?: string;
};

export type PackageResult = {
  log: string;
  failed: boolean;
};

export type PackageSource = {
  name: string;
  url?: string;
};

export type PackageReference = {
  name: string;
  version: string;
};

export type ProblemDetails = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
};

export type Project = {
  id: string;
  name: string;
  filePath: string;
  folder: string;
  version: string;
  packageReferences: PackageReference[];
  vnext: string;
  editingVersion: boolean;
  selectable: boolean;
  busy: boolean;
  log: string;
  status: string;
  latestVersion?: string;
  showPackageReferences?: boolean;
  kind: "project" | "group";
  packageGroupId?: string;
  packageGroupName?: string;
  sharesVersionFile?: boolean;
  versionFilePath?: string;
  versions?: string[];
  members?: PackageGroupMember[];
};

export type PackageGroupMember = {
  id: string;
  name: string;
  version: string;
  folder: string;
  tier: number;
  packageReferences: PackageReference[];
};

export type PackageGroup = {
  id: string;
  name: string;
  folder: string;
  versioningMode: string;
  version: string;
  versions: string[];
  projects: PackageGroupMember[];
};

export type ServerConfiguration = {
  allowPasswordAuthentication: boolean;
};

export type SnackbarStoreState = {
  visible: boolean;
  text: string;
  timeout: number;
};
