import { Pressable, Text, View } from 'react-native';
import { styles } from './styles';

export function Header({ title }) {
  return (
    <View style={styles.header}>
      <Text style={styles.headerText}>{title}</Text>
    </View>
  );
}

// Main button. While the request is running it is disabled, so it can't be pressed twice.
export function Button({ title, onPress, disabled, secondary }) {
  return (
    <Pressable
      onPress={onPress}
      disabled={disabled}
      style={[secondary ? styles.secondaryButton : styles.button, disabled && styles.disabled]}
    >
      <Text style={secondary ? styles.secondaryButtonText : styles.buttonText}>{title}</Text>
    </Pressable>
  );
}
