/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

export enum UserRole {
  User = 0,
  Admin = 1,
  Accountant = 2,
}

export enum SharedCalendarDayStatus {
  Off = 0,
  Working = 1,
  Holiday = 2,
  PublicHoliday = 3,
}

export enum HolidayRequestStatus {
  Pending = 0,
  Approved = 1,
  Rejected = 2,
  Cancelled = 3,
}

export enum HolidayTransactionType {
  Earned = 0,
  Used = 1,
  TransferredIn = 2,
  TransferredOut = 3,
  PaidOut = 4,
  Adjustment = 5,
  Reserved = 6,
}

export enum HolidayType {
  Week15 = 0,
  Week6 = 1,
}

export interface HolidayAccount {
  /** @format guid */
  id: string;
  userId: string;
  type: HolidayType;
  earnings: HolidayEarning[];
  transactions: HolidayTransaction[];
}

export interface HolidayEarning {
  /** @format guid */
  id: string;
  /** @format guid */
  holidayAccountId: string;
  userId: string;
  /** @format date */
  earnedDate: string;
  /** @format decimal */
  earnedHours: number;
  /** @format decimal */
  earnedDays: number;
  /** @format date */
  expiryDate: string;
}

export interface HolidayTransaction {
  /** @format guid */
  id: string;
  /** @format guid */
  holidayAccountId: string;
  /** @format guid */
  holidayEarningId?: string | null;
  /** @format guid */
  holidayRequestId?: string | null;
  /** @format decimal */
  amountHours: number;
  /** @format date */
  transactionDate: string;
  transactionType: HolidayTransactionType;
  description?: string | null;
  /** @format date */
  createdAt: string;
}

export interface EmployeebalanceDto {
  userId: string;
  username: string;
  /** @format decimal */
  week1_5Hours: number;
  /** @format decimal */
  week6Hours: number;
  /** @format decimal */
  totalHours: number;
}

export interface ProjectedBalanceDto {
  /** @format decimal */
  balanceHours: number;
  /** @format decimal */
  week1_5BalanceHours: number;
  /** @format decimal */
  week6BalanceHours: number;
  upcomingReservations: UpcomingReservationDto[];
  /** @format decimal */
  averageDailyHours: number;
}

export interface UpcomingReservationDto {
  /** @format guid */
  requestId: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
  /** @format decimal */
  reservedHours: number;
  accountType?: HolidayType | null;
}

export interface ExpiringHolidayDto {
  /** @format date */
  expiryDate: string;
  /** @format date */
  selectionDeadline: string;
  /** @format decimal */
  remainingDays: number;
  /** @format decimal */
  remainingHours: number;
  accountType: HolidayType;
}

export interface ExpiringHolidayReminderForAccountantDto {
  userId: string;
  userName: string;
  /** @format date */
  expiryDate: string;
  /** @format decimal */
  remainingDays: number;
  /** @format decimal */
  remainingHours: number;
  accountType: HolidayType;
}

export interface CalendarDayDTO {
  /** @format guid */
  id: string;
  /** @format date */
  date: string;
  name: string;
}

export interface CreateCalendarDayDTO {
  /** @format date */
  date: string;
  name: string;
}

export interface UserEarningsDto {
  /** @format decimal */
  availableWeek1_5Days: number;
  /** @format decimal */
  availableWeek6Days: number;
  /** @format decimal */
  availableWeek1_5Hours: number;
  /** @format decimal */
  availableWeek6Hours: number;
}

export interface HolidayRequestDto {
  /** @format guid */
  id: string;
  userName: string;
  /** @format date-time */
  createdAt: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
  status: HolidayRequestStatus;
  rejectionReason?: string | null;
  cancellationReason?: string | null;
  accountType?: HolidayType | null;
}

export interface CreateRequestDto {
  /** @format guid */
  holidayAccountId: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
}

export interface SharedCalendarEmployeeDto {
  userId: string;
  username: string;
  days: SharedCalendarDayDto[];
}

export interface SharedCalendarDayDto {
  /** @format date */
  date: string;
  status: SharedCalendarDayStatus;
}

export interface HolidayTransactionDto {
  /** @format guid */
  id: string;
  /** @format guid */
  holidayAccountId: string;
  /** @format guid */
  holidayEarningId?: string | null;
  /** @format guid */
  holidayRequestId?: string | null;
  /** @format decimal */
  amountHours: number;
  /** @format date */
  transactionDate: string;
  transactionType: HolidayTransactionType;
  description?: string | null;
  /** @format date */
  createdAt: string;
}

export interface CreateHolidayTransactionDto {
  /** @format guid */
  holidayAccountId: string;
  /** @format guid */
  holidayEarningId?: string | null;
  /** @format decimal */
  amountHours: number;
  /** @format date */
  transactionDate: string;
  transactionType: HolidayTransactionType;
  description?: string | null;
}

export interface HolidayTransactionOverviewDto {
  /** @format guid */
  id: string;
  /** @format date */
  transactionDate: string;
  /** @format date */
  createdAt: string;
  transactionType: HolidayTransactionType;
  description?: string | null;
  /** @format decimal */
  amountHours: number;
  accountType?: HolidayType | null;
}

export interface TransferOptionDto {
  /** @format int32 */
  maxDays: number;
  /** @format date */
  expiryDate?: string | null;
  /** @format decimal */
  hoursPerDay: number;
}

export interface CreateTransferRequestDto {
  /** @format int32 */
  days: number;
}

export interface TransferRequestDto {
  /** @format guid */
  id: string;
  userName: string;
  /** @format int32 */
  days: number;
  /** @format decimal */
  hours: number;
  /** @format date */
  fromExpiryDate: string;
  status: HolidayRequestStatus;
  /** @format date-time */
  createdAt: string;
  rejectionReason?: string | null;
}

export interface CreateUserDto {
  username: string;
  password: string;
  role: UserRole;
}

export interface User {
  userId: string;
  username: string;
  passwordHash: string;
  role: UserRole;
  isActive: boolean;
  holidayAccounts: HolidayAccount[];
  holidayRequests: HolidayRequest[];
}

export interface HolidayRequest {
  /** @format guid */
  id: string;
  userId: string;
  /** @format guid */
  holidayAccountId?: string | null;
  /** @format date-time */
  createdAt: string;
  cancellationReason?: string | null;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
  status: HolidayRequestStatus;
  approvedByUserId?: string | null;
  /** @format date-time */
  approvedAt?: string | null;
  rejectionReason?: string | null;
  user: User;
}

export interface UpdateUserDto {
  userId: string;
  username: string;
  password: string;
}

export interface LoginResponseDTO {
  token: string;
}

export interface LoginRequestDTO {
  username: string;
  password: string;
}

export interface WorkScheduleDto {
  /** @format date */
  effectiveFrom: string;
  /** @format decimal */
  monday: number;
  /** @format decimal */
  tuesday: number;
  /** @format decimal */
  wednesday: number;
  /** @format decimal */
  thursday: number;
  /** @format decimal */
  friday: number;
}

export interface CreateWorkScheduleDto {
  userId: string;
  /** @format date */
  effectiveFrom: string;
  /** @format decimal */
  monday: number;
  /** @format decimal */
  tuesday: number;
  /** @format decimal */
  wednesday: number;
  /** @format decimal */
  thursday: number;
  /** @format decimal */
  friday: number;
}

export interface AccountGetAccountByIdParams {
  /** @format guid */
  id?: string;
}

export interface AccountGetAvailableBalanceParams {
  /** @format guid */
  accountId?: string;
  /** @format date */
  date?: string;
}

export interface AccountGetProjectedBalanceParams {
  /** @format date */
  checkpoint?: string;
}

export interface EarningGetEarningsForUserParams {
  userId?: string;
}

export interface RequestUpdateRequestStatusParams {
  /** @format guid */
  requestId?: string;
  status?: HolidayRequestStatus;
  rejectionReason?: string | null;
}

export interface RequestCancelRequestParams {
  /** @format guid */
  requestId?: string;
}

export interface RequestCreateHolidayForUserParams {
  userId?: string;
}

export interface SharedCalendarGetSharedCalendarParams {
  /** @format date */
  start?: string;
  /** @format date */
  end?: string;
}

export interface TransactionGetTransactionHistoryParams {
  /** @format guid */
  accountId?: string;
}

export interface TransferUpdateTransferRequestStatusParams {
  /** @format guid */
  requestId?: string;
  status?: HolidayRequestStatus;
  rejectionReason?: string | null;
}

export interface UserGetUserByIdParams {
  id?: string;
}

export interface UserDeleteUserParams {
  userId?: string;
}

export interface WorkScheduleGetEffectiveWorkScheduleParams {
  userId?: string;
  /** @format date */
  date?: string;
}

export type QueryParamsType = Record<string | number, any>;
export type ResponseFormat = keyof Omit<Body, "body" | "bodyUsed">;

export interface FullRequestParams extends Omit<RequestInit, "body"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseFormat;
  /** request body */
  body?: unknown;
  /** base url */
  baseUrl?: string;
  /** request cancellation token */
  cancelToken?: CancelToken;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown> {
  baseUrl?: string;
  baseApiParams?: Omit<RequestParams, "baseUrl" | "cancelToken" | "signal">;
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<RequestParams | void> | RequestParams | void;
  customFetch?: typeof fetch;
}

export interface HttpResponse<D extends unknown, E extends unknown = unknown>
  extends Response {
  data: D;
  error: E;
}

type CancelToken = Symbol | string | number;

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "http://localhost:5178";
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private abortControllers = new Map<CancelToken, AbortController>();
  private customFetch = (...fetchParams: Parameters<typeof fetch>) =>
    fetch(...fetchParams);

  private baseApiParams: RequestParams = {
    credentials: "same-origin",
    headers: {},
    redirect: "follow",
    referrerPolicy: "no-referrer",
  };

  constructor(apiConfig: ApiConfig<SecurityDataType> = {}) {
    Object.assign(this, apiConfig);
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected encodeQueryParam(key: string, value: any) {
    const encodedKey = encodeURIComponent(key);
    return `${encodedKey}=${encodeURIComponent(typeof value === "number" ? value : `${value}`)}`;
  }

  protected addQueryParam(query: QueryParamsType, key: string) {
    return this.encodeQueryParam(key, query[key]);
  }

  protected addArrayQueryParam(query: QueryParamsType, key: string) {
    const value = query[key];
    return value.map((v: any) => this.encodeQueryParam(key, v)).join("&");
  }

  protected toQueryString(rawQuery?: QueryParamsType): string {
    const query = rawQuery || {};
    const keys = Object.keys(query).filter(
      (key) => "undefined" !== typeof query[key],
    );
    return keys
      .map((key) =>
        Array.isArray(query[key])
          ? this.addArrayQueryParam(query, key)
          : this.addQueryParam(query, key),
      )
      .join("&");
  }

  protected addQueryParams(rawQuery?: QueryParamsType): string {
    const queryString = this.toQueryString(rawQuery);
    return queryString ? `?${queryString}` : "";
  }

  private contentFormatters: Record<ContentType, (input: any) => any> = {
    [ContentType.Json]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.JsonApi]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.Text]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    [ContentType.FormData]: (input: any) => {
      if (input instanceof FormData) {
        return input;
      }

      return Object.keys(input || {}).reduce((formData, key) => {
        const property = input[key];
        formData.append(
          key,
          property instanceof Blob
            ? property
            : typeof property === "object" && property !== null
              ? JSON.stringify(property)
              : `${property}`,
        );
        return formData;
      }, new FormData());
    },
    [ContentType.UrlEncoded]: (input: any) => this.toQueryString(input),
  };

  protected mergeRequestParams(
    params1: RequestParams,
    params2?: RequestParams,
  ): RequestParams {
    return {
      ...this.baseApiParams,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...(this.baseApiParams.headers || {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected createAbortSignal = (
    cancelToken: CancelToken,
  ): AbortSignal | undefined => {
    if (this.abortControllers.has(cancelToken)) {
      const abortController = this.abortControllers.get(cancelToken);
      if (abortController) {
        return abortController.signal;
      }
      return void 0;
    }

    const abortController = new AbortController();
    this.abortControllers.set(cancelToken, abortController);
    return abortController.signal;
  };

  public abortRequest = (cancelToken: CancelToken) => {
    const abortController = this.abortControllers.get(cancelToken);

    if (abortController) {
      abortController.abort();
      this.abortControllers.delete(cancelToken);
    }
  };

  public request = async <T = any, E = any>({
    body,
    secure,
    path,
    type,
    query,
    format,
    baseUrl,
    cancelToken,
    ...params
  }: FullRequestParams): Promise<T> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || ContentType.Json];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== ContentType.FormData
            ? { "Content-Type": type }
            : {}),
        },
        signal:
          (cancelToken
            ? this.createAbortSignal(cancelToken)
            : requestParams.signal) || null,
        body:
          typeof body === "undefined" || body === null
            ? null
            : payloadFormatter(body),
      },
    ).then(async (response) => {
      const r = response as HttpResponse<T, E>;
      r.data = null as unknown as T;
      r.error = null as unknown as E;

      const responseToParse = responseFormat ? response.clone() : response;
      const data = !responseFormat
        ? r
        : await responseToParse[responseFormat]()
            .then((data) => {
              if (r.ok) {
                r.data = data;
              } else {
                r.error = data;
              }
              return r;
            })
            .catch((e) => {
              r.error = e;
              return r;
            });

      if (cancelToken) {
        this.abortControllers.delete(cancelToken);
      }

      if (!response.ok) throw data;
      return data.data;
    });
  };
}

/**
 * @title My Title
 * @version 1.0.0
 * @baseUrl http://localhost:5178
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  getAccountById = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetAccountById
     * @request GET:/GetAccountById
     * @secure
     */
    accountGetAccountById: (
      query: AccountGetAccountByIdParams = {},
      params: RequestParams = {},
    ) =>
      this.request<HolidayAccount, any>({
        path: `/GetAccountById`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getAccountsForUser = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetAccountsForUser
     * @request GET:/GetAccountsForUser
     * @secure
     */
    accountGetAccountsForUser: (params: RequestParams = {}) =>
      this.request<HolidayAccount[], any>({
        path: `/GetAccountsForUser`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getAccountOverview = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetAccountOverview
     * @request GET:/GetAccountOverview
     * @secure
     */
    accountGetAccountOverview: (params: RequestParams = {}) =>
      this.request<EmployeebalanceDto[], any>({
        path: `/GetAccountOverview`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getAvailableBalance = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetAvailableBalance
     * @request GET:/GetAvailableBalance
     * @secure
     */
    accountGetAvailableBalance: (
      query: AccountGetAvailableBalanceParams = {},
      params: RequestParams = {},
    ) =>
      this.request<number, any>({
        path: `/GetAvailableBalance`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getProjectedBalance = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetProjectedBalance
     * @request GET:/GetProjectedBalance
     * @secure
     */
    accountGetProjectedBalance: (
      query: AccountGetProjectedBalanceParams = {},
      params: RequestParams = {},
    ) =>
      this.request<ProjectedBalanceDto, any>({
        path: `/GetProjectedBalance`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getExpiringHolidays = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetExpiringHolidays
     * @request GET:/GetExpiringHolidays
     * @secure
     */
    accountGetExpiringHolidays: (params: RequestParams = {}) =>
      this.request<ExpiringHolidayDto[], any>({
        path: `/GetExpiringHolidays`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getHolidayExpiryReminders = {
    /**
     * No description
     *
     * @tags Account
     * @name AccountGetHolidayExpiryReminders
     * @request GET:/GetHolidayExpiryReminders
     * @secure
     */
    accountGetHolidayExpiryReminders: (params: RequestParams = {}) =>
      this.request<ExpiringHolidayReminderForAccountantDto[], any>({
        path: `/GetHolidayExpiryReminders`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  createCalendarDay = {
    /**
     * No description
     *
     * @tags CalendarDay
     * @name CalendarDayCreateCalendarDay
     * @request POST:/CreateCalendarDay
     * @secure
     */
    calendarDayCreateCalendarDay: (
      data: CreateCalendarDayDTO,
      params: RequestParams = {},
    ) =>
      this.request<CalendarDayDTO, any>({
        path: `/CreateCalendarDay`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),
  };
  getEarningsForUser = {
    /**
     * No description
     *
     * @tags Earning
     * @name EarningGetEarningsForUser
     * @request GET:/GetEarningsForUser
     * @secure
     */
    earningGetEarningsForUser: (
      query: EarningGetEarningsForUserParams = {},
      params: RequestParams = {},
    ) =>
      this.request<UserEarningsDto, any>({
        path: `/GetEarningsForUser`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getAllRequests = {
    /**
     * No description
     *
     * @tags Request
     * @name RequestGetAllRequests
     * @request GET:/GetAllRequests
     * @secure
     */
    requestGetAllRequests: (params: RequestParams = {}) =>
      this.request<HolidayRequestDto[], any>({
        path: `/GetAllRequests`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getRequestsForUser = {
    /**
     * No description
     *
     * @tags Request
     * @name RequestGetRequestsForUser
     * @request GET:/GetRequestsForUser
     * @secure
     */
    requestGetRequestsForUser: (params: RequestParams = {}) =>
      this.request<HolidayRequestDto[], any>({
        path: `/GetRequestsForUser`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  createRequest = {
    /**
     * No description
     *
     * @tags Request
     * @name RequestCreateRequest
     * @request POST:/CreateRequest
     * @secure
     */
    requestCreateRequest: (
      data: CreateRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/CreateRequest`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),
  };
  updateRequestStatus = {
    /**
     * No description
     *
     * @tags Request
     * @name RequestUpdateRequestStatus
     * @request PUT:/UpdateRequestStatus
     * @secure
     */
    requestUpdateRequestStatus: (
      query: RequestUpdateRequestStatusParams = {},
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/UpdateRequestStatus`,
        method: "PUT",
        query: query,
        secure: true,
        ...params,
      }),
  };
  cancelRequest = {
    /**
     * No description
     *
     * @tags Request
     * @name RequestCancelRequest
     * @request PUT:/CancelRequest
     * @secure
     */
    requestCancelRequest: (
      query: RequestCancelRequestParams = {},
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/CancelRequest`,
        method: "PUT",
        query: query,
        secure: true,
        ...params,
      }),
  };
  createHolidayForUser = {
    /**
     * No description
     *
     * @tags Request
     * @name RequestCreateHolidayForUser
     * @request POST:/CreateHolidayForUser
     * @secure
     */
    requestCreateHolidayForUser: (
      query: RequestCreateHolidayForUserParams = {},
      data: CreateRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/CreateHolidayForUser`,
        method: "POST",
        query: query,
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),
  };
  getSharedCalendar = {
    /**
     * No description
     *
     * @tags SharedCalendar
     * @name SharedCalendarGetSharedCalendar
     * @request GET:/GetSharedCalendar
     * @secure
     */
    sharedCalendarGetSharedCalendar: (
      query: SharedCalendarGetSharedCalendarParams = {},
      params: RequestParams = {},
    ) =>
      this.request<SharedCalendarEmployeeDto[], any>({
        path: `/GetSharedCalendar`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getTransactionHistory = {
    /**
     * No description
     *
     * @tags Transaction
     * @name TransactionGetTransactionHistory
     * @request GET:/GetTransactionHistory
     * @secure
     */
    transactionGetTransactionHistory: (
      query: TransactionGetTransactionHistoryParams = {},
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransactionDto[], any>({
        path: `/GetTransactionHistory`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  createTransaction = {
    /**
     * No description
     *
     * @tags Transaction
     * @name TransactionCreateTransaction
     * @request POST:/CreateTransaction
     * @secure
     */
    transactionCreateTransaction: (
      data: CreateHolidayTransactionDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransactionDto, any>({
        path: `/CreateTransaction`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),
  };
  getTransactionHistoryForUser = {
    /**
     * No description
     *
     * @tags Transaction
     * @name TransactionGetTransactionHistoryForUser
     * @request GET:/GetTransactionHistoryForUser
     * @secure
     */
    transactionGetTransactionHistoryForUser: (params: RequestParams = {}) =>
      this.request<HolidayTransactionOverviewDto[], any>({
        path: `/GetTransactionHistoryForUser`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getTransferOption = {
    /**
     * No description
     *
     * @tags Transfer
     * @name TransferGetTransferOption
     * @request GET:/GetTransferOption
     * @secure
     */
    transferGetTransferOption: (params: RequestParams = {}) =>
      this.request<TransferOptionDto, any>({
        path: `/GetTransferOption`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  createTransferRequest = {
    /**
     * No description
     *
     * @tags Transfer
     * @name TransferCreateTransferRequest
     * @request POST:/CreateTransferRequest
     * @secure
     */
    transferCreateTransferRequest: (
      data: CreateTransferRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/CreateTransferRequest`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),
  };
  getTransferRequestsForUser = {
    /**
     * No description
     *
     * @tags Transfer
     * @name TransferGetTransferRequestsForUser
     * @request GET:/GetTransferRequestsForUser
     * @secure
     */
    transferGetTransferRequestsForUser: (params: RequestParams = {}) =>
      this.request<TransferRequestDto[], any>({
        path: `/GetTransferRequestsForUser`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getAllTransferRequests = {
    /**
     * No description
     *
     * @tags Transfer
     * @name TransferGetAllTransferRequests
     * @request GET:/GetAllTransferRequests
     * @secure
     */
    transferGetAllTransferRequests: (params: RequestParams = {}) =>
      this.request<TransferRequestDto[], any>({
        path: `/GetAllTransferRequests`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  updateTransferRequestStatus = {
    /**
     * No description
     *
     * @tags Transfer
     * @name TransferUpdateTransferRequestStatus
     * @request PUT:/UpdateTransferRequestStatus
     * @secure
     */
    transferUpdateTransferRequestStatus: (
      query: TransferUpdateTransferRequestStatusParams = {},
      params: RequestParams = {},
    ) =>
      this.request<Blob, any>({
        path: `/UpdateTransferRequestStatus`,
        method: "PUT",
        query: query,
        secure: true,
        ...params,
      }),
  };
  createUser = {
    /**
     * No description
     *
     * @tags User
     * @name UserCreateUser
     * @request POST:/CreateUser
     * @secure
     */
    userCreateUser: (data: CreateUserDto, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/CreateUser`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),
  };
  getUsers = {
    /**
     * No description
     *
     * @tags User
     * @name UserGetUsers
     * @request GET:/GetUsers
     * @secure
     */
    userGetUsers: (params: RequestParams = {}) =>
      this.request<User[], any>({
        path: `/GetUsers`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),
  };
  getUserById = {
    /**
     * No description
     *
     * @tags User
     * @name UserGetUserById
     * @request GET:/GetUserById
     * @secure
     */
    userGetUserById: (
      query: UserGetUserByIdParams = {},
      params: RequestParams = {},
    ) =>
      this.request<User, any>({
        path: `/GetUserById`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  updateUser = {
    /**
     * No description
     *
     * @tags User
     * @name UserUpdateUser
     * @request PUT:/UpdateUser
     * @secure
     */
    userUpdateUser: (data: UpdateUserDto, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/UpdateUser`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),
  };
  deleteUser = {
    /**
     * No description
     *
     * @tags User
     * @name UserDeleteUser
     * @request DELETE:/DeleteUser
     * @secure
     */
    userDeleteUser: (
      query: UserDeleteUserParams = {},
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/DeleteUser`,
        method: "DELETE",
        query: query,
        secure: true,
        ...params,
      }),
  };
  login = {
    /**
     * No description
     *
     * @tags User
     * @name UserLogin
     * @request POST:/login
     * @secure
     */
    userLogin: (data: LoginRequestDTO, params: RequestParams = {}) =>
      this.request<LoginResponseDTO, any>({
        path: `/login`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),
  };
  getEffectiveWorkSchedule = {
    /**
     * No description
     *
     * @tags WorkSchedule
     * @name WorkScheduleGetEffectiveWorkSchedule
     * @request GET:/GetEffectiveWorkSchedule
     * @secure
     */
    workScheduleGetEffectiveWorkSchedule: (
      query: WorkScheduleGetEffectiveWorkScheduleParams = {},
      params: RequestParams = {},
    ) =>
      this.request<WorkScheduleDto, any>({
        path: `/GetEffectiveWorkSchedule`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),
  };
  createWorkSchedule = {
    /**
     * No description
     *
     * @tags WorkSchedule
     * @name WorkScheduleCreateWorkSchedule
     * @request POST:/CreateWorkSchedule
     * @secure
     */
    workScheduleCreateWorkSchedule: (
      data: CreateWorkScheduleDto,
      params: RequestParams = {},
    ) =>
      this.request<WorkScheduleDto, any>({
        path: `/CreateWorkSchedule`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),
  };
}
