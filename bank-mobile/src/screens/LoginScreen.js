import { useState } from 'react';
import { Text, TextInput, View } from 'react-native';
import { login } from '../api';
import { Button, Header } from '../components';
import { styles } from '../styles';

// Login of a bank client. Each client pays from their own account.
export default function LoginScreen({ onLogin }) {
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  async function submit() {
    setError('');
    setLoading(true);
    try {
      const response = await login(username, password);
      onLogin(response.token, response.ownerName);
    } catch (e) {
      setError(e.message);
    } finally {
      setLoading(false);
    }
  }

  return (
    <View style={styles.screen}>
      <Header title="Bank" />
      <View style={styles.content}>
        <View style={styles.card}>
          <Text style={styles.title}>Log in</Text>
          <Text style={styles.label}>Username</Text>
          <TextInput style={styles.input} value={username} onChangeText={setUsername} autoCapitalize="none" autoCorrect={false} />
          <Text style={styles.label}>Password</Text>
          <TextInput style={styles.input} value={password} onChangeText={setPassword} secureTextEntry />
          {error ? <Text style={styles.error}>{error}</Text> : null}
          <Button title="Log in" onPress={submit} disabled={loading || !username || !password} />
        </View>
      </View>
    </View>
  );
}
