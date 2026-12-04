import axios, { type AxiosError, type AxiosRequestConfig } from 'axios'

// Every generated hook calls this. Without it the hooks return the whole AxiosResponse and
// every component reads `data.data`.
export const sendApiRequestAndReturnBody = <T>(
  config: AxiosRequestConfig,
  options?: AxiosRequestConfig,
): Promise<T> => axios.request<T>({ ...config, ...options }).then((response) => response.data)

// Orval looks this type up by name. Without it the generated error types become the problem body
// itself, while axios actually throws an AxiosError carrying that body in `response.data`.
export type ErrorType<Error> = AxiosError<Error>
