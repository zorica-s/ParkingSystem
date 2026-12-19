import { StyleSheet } from 'react-native';

// Same purple as the bank payment page.
export const colors = {
  primary: '#6a1b9a',
  background: '#f2f4f7',
  text: '#222',
  muted: '#666',
  error: '#c62828',
  success: '#2e7d32',
};

export const styles = StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.background },
  header: { paddingTop: 48, paddingBottom: 14, paddingHorizontal: 20, backgroundColor: colors.primary },
  headerText: { color: 'white', fontSize: 20, fontWeight: 'bold' },
  content: { padding: 20 },
  card: { backgroundColor: 'white', borderRadius: 8, padding: 20, marginBottom: 16 },
  title: { fontSize: 22, fontWeight: 'bold', color: colors.text, marginBottom: 12 },
  label: { fontSize: 14, color: colors.muted, marginTop: 8 },
  value: { fontSize: 16, color: colors.text, marginTop: 2 },
  amount: { fontSize: 30, fontWeight: 'bold', color: colors.text, marginVertical: 8 },
  input: {
    borderWidth: 1, borderColor: '#ccc', borderRadius: 4, padding: 10,
    fontSize: 16, marginTop: 4, marginBottom: 12, backgroundColor: 'white',
  },
  button: { backgroundColor: colors.primary, borderRadius: 4, padding: 14, alignItems: 'center', marginTop: 8 },
  buttonText: { color: 'white', fontSize: 16, fontWeight: 'bold' },
  secondaryButton: { borderWidth: 1, borderColor: colors.primary, borderRadius: 4, padding: 14, alignItems: 'center', marginTop: 8 },
  secondaryButtonText: { color: colors.primary, fontSize: 16 },
  disabled: { opacity: 0.5 },
  error: { color: colors.error, marginVertical: 8 },
  success: { color: colors.success, fontSize: 20, fontWeight: 'bold', marginBottom: 8 },
  muted: { color: colors.muted },
});
