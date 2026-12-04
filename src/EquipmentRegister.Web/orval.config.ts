import { defineConfig } from 'orval'

export default defineConfig({
  api: {
    input: '../../docs/openapi.json',
    output: {
      target: './src/api',
      schemas: './src/api/model',
      client: 'react-query',
      httpClient: 'axios',
      mode: 'tags-split',
      // Deletes src/api before writing, so nothing hand-written may live there.
      clean: true,
      // Orval reads exactOptionalPropertyTypes from here. tsconfig.json only lists references, so
      // without this line the generated requests pass `signal: undefined` and fail to compile.
      tsconfig: './tsconfig.app.json',
      override: {
        mutator: {
          path: './src/lib/sendApiRequestAndReturnBody.ts',
          name: 'sendApiRequestAndReturnBody',
        },
      },
    },
  },
})
