import { useState } from 'react';
import api from './axiosInstance';
import { errorMessage } from './useRequest';

export function useMutation(onSuccess) {
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  async function save(method, url, data) {
    setError("");
    setPending(true);
    try {
      await api({ method, url, data });
      onSuccess();
    } catch (failure) {
      setError(errorMessage(failure));
    } finally {
      setPending(false);
    }
  }
  return { pending, error, save };
}

