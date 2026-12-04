// 對應後端 docs/api.md 的 JSON 形狀（ASP.NET Core 預設 camelCase）。

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** 缺失定義（defects）與區域（zones）共用的選項資料。 */
export interface OptionDto {
  id: string;
  code: string;
  name: string;
  rowVersion: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface ProjectDto {
  id: string;
  code: string;
  name: string;
  address: string | null;
  /** yyyy-MM-dd */
  inspectionDate: string | null;
  remark: string | null;
  rowVersion: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface ProjectInput {
  code: string;
  name: string;
  address: string | null;
  inspectionDate: string | null;
  remark: string | null;
  rowVersion?: string | null;
}

export interface PlanSheetDto {
  id: string;
  projectId: string;
  name: string;
  imagePath: string;
  imageWidth: number;
  imageHeight: number;
  rowVersion: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface PlanSheetCreateInput {
  name: string;
  imagePath: string;
  imageWidth: number;
  imageHeight: number;
}

export interface PointDefectDto {
  defectId: string;
  code: string;
  name: string;
}

export interface PointPhotoDto {
  id: string;
  fileName: string;
  storagePath: string;
  sortOrder: number;
  createdAt: string;
}

export interface InspectionPointDto {
  id: string;
  planSheetId: string;
  number: number;
  /** 比例座標，圖片左上角為原點，0..1 */
  x: number;
  y: number;
  zoneId: string | null;
  zoneCode: string | null;
  zoneName: string | null;
  note: string | null;
  defects: PointDefectDto[];
  photos: PointPhotoDto[];
  rowVersion: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface InspectionPointInput {
  x: number;
  y: number;
  zoneId: string | null;
  defectIds: string[];
  note: string | null;
  rowVersion?: string | null;
}

export interface PointPhotoInput {
  fileName: string;
  storagePath: string;
}
